using System.Runtime.InteropServices;

namespace Sholto.App.SystemResources;

/// <summary>NVML loaded by name at run time (<c>libnvidia-ml.so.1</c> on Linux, <c>nvml.dll</c> on Windows; both ship with the
/// NVIDIA driver, so there is nothing to bundle). This is the one place that talks to native code: the exports are bound as
/// delegates on an instance, so there is no static P/Invoke surface and a missing driver is just a false from
/// <see cref="TryInitialize"/>. The delegates are bound once; a call allocates nothing.</summary>
public sealed class NvmlLibrary(string libraryName) : INvmlLibrary
{
    private const int Success = 0;
    private const int NameBufferSize = 96;

    private readonly string _libraryName = libraryName;
    private readonly byte[] _nameBuffer = new byte[NameBufferSize];
    private GetHandle? _getHandle;
    private GetName? _getName;
    private GetUtilization? _getUtilization;
    private GetMemory? _getMemory;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Init();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetHandle(uint index, out nint device);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetName(nint device, byte[] name, uint length);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetUtilization(nint device, out Utilization utilization);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetMemory(nint device, out Memory memory);

    [StructLayout(LayoutKind.Sequential)] private struct Utilization { public uint Gpu; public uint Memory; }
    [StructLayout(LayoutKind.Sequential)] private struct Memory { public ulong Total; public ulong Free; public ulong Used; }

    public bool TryInitialize()
    {
        try
        {
            if (!NativeLibrary.TryLoad(_libraryName, out var lib)) return false;
            var init = Bind<Init>(lib, "nvmlInit_v2");
            _getHandle = Bind<GetHandle>(lib, "nvmlDeviceGetHandleByIndex_v2");
            _getName = Bind<GetName>(lib, "nvmlDeviceGetName");
            _getUtilization = Bind<GetUtilization>(lib, "nvmlDeviceGetUtilizationRates");
            _getMemory = Bind<GetMemory>(lib, "nvmlDeviceGetMemoryInfo");
            return init is not null && _getHandle is not null && _getName is not null && _getUtilization is not null
                && _getMemory is not null && init() == Success;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or MarshalDirectiveException)
        {
            return false;
        }
    }

    public bool TryGetDevice(uint index, out nint device)
    {
        device = 0;
        return _getHandle is { } f && f(index, out device) == Success;
    }

    public bool TryGetName(nint device, out string name)
    {
        name = "";
        if (_getName is not { } f || f(device, _nameBuffer, NameBufferSize) != Success) return false;
        int len = Array.IndexOf(_nameBuffer, (byte)0);
        name = System.Text.Encoding.ASCII.GetString(_nameBuffer, 0, len < 0 ? NameBufferSize : len);
        return true;
    }

    public bool TryGetUtilization(nint device, out uint gpuPercent)
    {
        gpuPercent = 0;
        if (_getUtilization is not { } f || f(device, out var u) != Success) return false;
        gpuPercent = u.Gpu;
        return true;
    }

    public bool TryGetMemory(nint device, out ulong totalBytes, out ulong usedBytes)
    {
        totalBytes = usedBytes = 0;
        if (_getMemory is not { } f || f(device, out var m) != Success) return false;
        totalBytes = m.Total;
        usedBytes = m.Used;
        return true;
    }

    private T? Bind<T>(nint lib, string export) where T : Delegate =>
        NativeLibrary.TryGetExport(lib, export, out var address) ? Marshal.GetDelegateForFunctionPointer<T>(address) : null;
}
