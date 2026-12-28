using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;
using SBTraySwitch.Models;

namespace SBTraySwitch.Services;

public sealed class SoundBlasterDevice
{
    public SoundBlasterDevice(string deviceName, object nativeDevice)
    {
        DeviceName = deviceName;
        NativeDevice = nativeDevice;
    }

    public string DeviceName { get; }
    internal object NativeDevice { get; }

    public override string ToString() => DeviceName;
}

public sealed class SoundBlasterService : IDisposable
{
    public const string SndCrUsbClsid = "{495E4C24-85ED-4f19-885E-C2D01D7EA26C}";
    public const string SndCrUsbRelativePath = @"Platform\SndCrUSB.dll";
    public const string DevicesDllRelativePath = @"Platform\Creative.Platform.Devices.dll";
    private const string Log4NetRelativePath = @"Package\log4net.dll";

    private const string MultiplexOutputFeatureId = "MultiplexOutputFeatureId";
    private const string MultiplexOutputParameterId = "MultiplexOutputParameterId";
    private const string StereoDirectFeatureId = "StereoDirectFeatureId";
    private const string StereoDirectParameterId = "StereoDirectParameterId";

    // Creative's actual event name contains the typo "Hanlder".
    private const string OutputChangedEventName = "EffectParameterValueChangedHanlder";
    private const string OutputChangedDelegateTypeName = "Creative.Platform.Devices.Selections.EffectParameterValueChangedDelegate";

    private readonly object _sync = new();
    private readonly List<SoundBlasterDevice> _devices = new();

    private string? _loadedDirectory;
    private Assembly? _devicesAssembly;
    private dynamic? _deviceManager;
    private dynamic? _endpointService;
    private dynamic? _outputModeFeature;
    private dynamic? _stereoDirectFeature;
    private Delegate? _outputChangedDelegate;
    private EventInfo? _outputChangedEventInfo;
    private bool _assemblyResolverAttached;

    public event EventHandler<OutputMode>? OutputModeChanged;

    public IReadOnlyList<SoundBlasterDevice> Devices => _devices;
    public SoundBlasterDevice? ActiveDevice { get; private set; }
    public bool IsInitialized => _deviceManager != null && _endpointService != null;

    public static bool VerifyDirectory(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        string devicesDll = Path.Combine(directory, DevicesDllRelativePath);
        return File.Exists(devicesDll);
    }

    public static bool IsComDllRegistered(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        string expectedFullPath = Path.GetFullPath(Path.Combine(directory, SndCrUsbRelativePath));
        if (!File.Exists(expectedFullPath))
        {
            return false;
        }

        try
        {
            using var clsidKey = Registry.ClassesRoot.OpenSubKey($@"CLSID\{SndCrUsbClsid}\InprocServer32");
            string? registeredPath = clsidKey?.GetValue(null) as string;
            if (string.IsNullOrWhiteSpace(registeredPath))
            {
                return false;
            }

            return string.Equals(Path.GetFullPath(registeredPath), expectedFullPath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool TryRegisterComDllElevated(string directory, out string? error)
    {
        error = null;
        string dllPath = Path.Combine(directory, SndCrUsbRelativePath);
        if (!File.Exists(dllPath))
        {
            error = $"File not found: {dllPath}";
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "regsvr32.exe",
                Arguments = $"/s \"{dllPath}\"",
                UseShellExecute = true,
                Verb = "runas"
            };

            using var process = Process.Start(startInfo);
            process?.WaitForExit(15000);
            return IsComDllRegistered(directory);
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public void Initialize(string sbDirectory, string? preferredDeviceName)
    {
        lock (_sync)
        {
            string normalizedDir = Path.GetFullPath(sbDirectory.Trim());
            if (!VerifyDirectory(normalizedDir))
            {
                throw new FileNotFoundException(
                    $"Creative.Platform.Devices.dll not found under '{normalizedDir}'.",
                    Path.Combine(normalizedDir, DevicesDllRelativePath));
            }

            if (_devicesAssembly == null || !string.Equals(_loadedDirectory, normalizedDir, StringComparison.OrdinalIgnoreCase))
            {
                DetachOutputFeatureSubscription();
                _loadedDirectory = normalizedDir;
                AttachAssemblyResolver();

                string log4NetPath = Path.Combine(normalizedDir, Log4NetRelativePath);
                if (File.Exists(log4NetPath))
                {
                    Assembly.LoadFrom(log4NetPath);
                }

                string devicesDllPath = Path.Combine(normalizedDir, DevicesDllRelativePath);
                _devicesAssembly = Assembly.LoadFrom(devicesDllPath);

                Type dmType = _devicesAssembly.GetType("Creative.Platform.Devices.Models.DeviceManager", throwOnError: true)!;
                MethodInfo dmGetInstance = dmType.GetMethod("get_Instance")
                                           ?? throw new MissingMethodException("DeviceManager.get_Instance not found.");
                _deviceManager = dmGetInstance.Invoke(null, null);
                _deviceManager!.Initialize();

                Type epSvcType = _devicesAssembly.GetType("Creative.Platform.Devices.Selections.DeviceEndpointSelectionService", throwOnError: true)!;
                MethodInfo epGetInstance = epSvcType.GetMethod("get_Instance")
                                           ?? throw new MissingMethodException("DeviceEndpointSelectionService.get_Instance not found.");
                _endpointService = epGetInstance.Invoke(null, null);
            }
            else
            {
                TryRefreshDeviceManager();
            }

            ReloadDiscoveredDevices(preferredDeviceName);
        }
    }

    public void RefreshDevices(string? preferredDeviceName)
    {
        lock (_sync)
        {
            if (_deviceManager == null)
            {
                throw new InvalidOperationException("SoundBlasterService is not initialized.");
            }

            DetachOutputFeatureSubscription();
            ActiveDevice = null;

            TryRefreshDeviceManager();
            ReloadDiscoveredDevices(preferredDeviceName);
        }
    }

    public void SelectDevice(string deviceName)
    {
        lock (_sync)
        {
            SoundBlasterDevice? match = _devices.FirstOrDefault(d =>
                string.Equals(d.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));

            if (match == null)
            {
                throw new InvalidOperationException($"Device '{deviceName}' was not found.");
            }

            ActivateDevice(match);
        }
    }

    public OutputMode GetCurrentOutputMode()
    {
        lock (_sync)
        {
            EnsureActiveFeature();
            uint value = _outputModeFeature!.GetValue<uint>(MultiplexOutputParameterId);
            return MapOutputMode(value);
        }
    }

    public bool? GetDirectMode()
    {
        lock (_sync)
        {
            EnsureActiveFeature();
            if (_stereoDirectFeature == null)
            {
                return null;
            }

            try
            {
                uint value = _stereoDirectFeature.GetValue<uint>(StereoDirectParameterId);
                return value == 1U;
            }
            catch
            {
                return null;
            }
        }
    }

    public OutputMode SetOutputMode(
        OutputMode targetMode,
        bool manageDirectMode,
        bool headphonesDirectMode,
        bool speakersDirectMode)
    {
        if (targetMode != OutputMode.Headphones && targetMode != OutputMode.Speakers)
        {
            throw new ArgumentOutOfRangeException(nameof(targetMode), targetMode, "Target mode must be Headphones or Speakers.");
        }

        lock (_sync)
        {
            EnsureActiveFeature();

            uint currentValue = _outputModeFeature!.GetValue<uint>(MultiplexOutputParameterId);
            uint targetValue = (uint)targetMode;
            if (currentValue != targetValue)
            {
                _outputModeFeature.SetValue<uint>(targetValue, MultiplexOutputParameterId);
            }

            if (manageDirectMode)
            {
                bool enableDirect = targetMode == OutputMode.Headphones ? headphonesDirectMode : speakersDirectMode;
                ApplyDirectMode(enableDirect);
            }

            return targetMode;
        }
    }

    public OutputMode ToggleOutputMode(
        bool manageDirectMode,
        bool headphonesDirectMode,
        bool speakersDirectMode)
    {
        lock (_sync)
        {
            OutputMode current = GetCurrentOutputMode();
            OutputMode target = current == OutputMode.Headphones ? OutputMode.Speakers : OutputMode.Headphones;
            return SetOutputMode(target, manageDirectMode, headphonesDirectMode, speakersDirectMode);
        }
    }

    private void ApplyDirectMode(bool enable)
    {
        if (_stereoDirectFeature == null)
        {
            return;
        }

        try
        {
            uint targetValue = enable ? 1U : 0U;
            uint currentValue = _stereoDirectFeature.GetValue<uint>(StereoDirectParameterId);
            if (currentValue != targetValue)
            {
                _stereoDirectFeature.SetValue<uint>(targetValue, StereoDirectParameterId);
            }
        }
        catch
        {
            // Ignore if the active device does not support toggling Stereo Direct Mode.
        }
    }

    private void TryRefreshDeviceManager()
    {
        try
        {
            _deviceManager?.Refresh();
        }
        catch
        {
            try
            {
                _deviceManager?.Initialize();
            }
            catch
            {
                // Surface actual device absence via ReloadDiscoveredDevices below.
            }
        }
    }

    private void ReloadDiscoveredDevices(string? preferredDeviceName)
    {
        _devices.Clear();

        foreach (dynamic nativeDevice in _deviceManager!.DiscoveredDevices)
        {
            string name = Convert.ToString(nativeDevice.DeviceName) ?? "Sound Blaster";
            _devices.Add(new SoundBlasterDevice(name, (object)nativeDevice));
        }

        if (_devices.Count == 0)
        {
            ActiveDevice = null;
            return;
        }

        SoundBlasterDevice selected = _devices.FirstOrDefault(d =>
            !string.IsNullOrWhiteSpace(preferredDeviceName) &&
            string.Equals(d.DeviceName, preferredDeviceName, StringComparison.OrdinalIgnoreCase))
            ?? _devices[0];

        ActivateDevice(selected);
    }

    private void ActivateDevice(SoundBlasterDevice device)
    {
        if (ActiveDevice != null && ReferenceEquals(ActiveDevice.NativeDevice, device.NativeDevice))
        {
            return;
        }

        DetachOutputFeatureSubscription();

        ActiveDevice = device;
        _outputModeFeature = _endpointService!.GetAggregatedFeature((dynamic)device.NativeDevice, MultiplexOutputFeatureId);
        if (_outputModeFeature == null)
        {
            throw new InvalidOperationException($"Device '{device.DeviceName}' does not expose '{MultiplexOutputFeatureId}'.");
        }

        try
        {
            _stereoDirectFeature = _endpointService.GetAggregatedFeature((dynamic)device.NativeDevice, StereoDirectFeatureId);
        }
        catch
        {
            _stereoDirectFeature = null;
        }

        AttachOutputFeatureSubscription();
    }

    private void AttachOutputFeatureSubscription()
    {
        object? featureObj = _outputModeFeature;
        Assembly? devicesAssembly = _devicesAssembly;
        if (featureObj == null || devicesAssembly == null)
        {
            return;
        }

        try
        {
            Type featureType = featureObj.GetType();
            EventInfo? eventInfo = featureType.GetEvent(OutputChangedEventName, BindingFlags.Public | BindingFlags.Instance);
            Type? delegateType = devicesAssembly.GetType(OutputChangedDelegateTypeName, throwOnError: false);

            if (eventInfo != null && delegateType != null)
            {
                Delegate handler = Delegate.CreateDelegate(delegateType, this, nameof(OnNativeOutputParameterChanged));
                eventInfo.AddEventHandler(featureObj, handler);
                _outputChangedEventInfo = eventInfo;
                _outputChangedDelegate = handler;
            }
        }
        catch
        {
            _outputChangedEventInfo = null;
            _outputChangedDelegate = null;
        }
    }

    private void DetachOutputFeatureSubscription()
    {
        object? featureObj = _outputModeFeature;
        EventInfo? eventInfo = _outputChangedEventInfo;
        Delegate? handler = _outputChangedDelegate;
        if (featureObj != null && eventInfo != null && handler != null)
        {
            try
            {
                eventInfo.RemoveEventHandler(featureObj, handler);
            }
            catch
            {
                // Ignore unsubscribe errors on torn-down native objects.
            }
        }

        _outputChangedEventInfo = null;
        _outputChangedDelegate = null;
        _outputModeFeature = null;
        _stereoDirectFeature = null;
    }

    private void OnNativeOutputParameterChanged(object parameters)
    {
        try
        {
            OutputMode mode;
            lock (_sync)
            {
                if (_outputModeFeature == null)
                {
                    return;
                }

                uint value = _outputModeFeature.GetValue<uint>(MultiplexOutputParameterId);
                mode = MapOutputMode(value);
            }

            if (mode != OutputMode.Unknown)
            {
                OutputModeChanged?.Invoke(this, mode);
            }
        }
        catch
        {
            // Swallow background callback exceptions so the native event loop remains intact.
        }
    }

    private void EnsureActiveFeature()
    {
        if (_outputModeFeature == null || ActiveDevice == null)
        {
            throw new InvalidOperationException("No active Sound Blaster device is connected.");
        }
    }

    private static OutputMode MapOutputMode(uint value) => value switch
    {
        2U => OutputMode.Speakers,
        4U => OutputMode.Headphones,
        _ => OutputMode.Unknown
    };

    private void AttachAssemblyResolver()
    {
        if (_assemblyResolverAttached)
        {
            return;
        }

        AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
        _assemblyResolverAttached = true;
    }

    private Assembly? OnAssemblyResolve(object? sender, ResolveEventArgs args)
    {
        string? dir = _loadedDirectory;
        if (string.IsNullOrWhiteSpace(dir))
        {
            return null;
        }

        string simpleName = new AssemblyName(args.Name).Name;
        if (string.IsNullOrWhiteSpace(simpleName))
        {
            return null;
        }

        string platformCandidate = Path.Combine(dir, "Platform", simpleName + ".dll");
        if (File.Exists(platformCandidate))
        {
            return Assembly.LoadFrom(platformCandidate);
        }

        string packageCandidate = Path.Combine(dir, "Package", simpleName + ".dll");
        if (File.Exists(packageCandidate))
        {
            return Assembly.LoadFrom(packageCandidate);
        }

        return null;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            DetachOutputFeatureSubscription();
            ActiveDevice = null;
        }

        if (_assemblyResolverAttached)
        {
            AppDomain.CurrentDomain.AssemblyResolve -= OnAssemblyResolve;
            _assemblyResolverAttached = false;
        }
    }
}
