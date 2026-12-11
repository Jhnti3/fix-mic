using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FixMic
{
    internal enum MicrophoneStatus
    {
        Paused,
        Looking,
        Locked,
        NoDevice,
        Unavailable
    }

    internal sealed class MicrophoneLock : IDisposable
    {
        private const int DeviceNotFound = unchecked((int)0x80070490);
        private const int Capture = 1;
        private const int ConsoleRole = 0;
        private const int AllComContexts = 23;
        private const long DeviceCheckInterval = 1000;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private IMMDeviceEnumerator enumerator;
        private IAudioEndpointVolume endpoint;
        private string endpointId;
        private long nextDeviceCheck;
        private bool active;

        internal MicrophoneStatus Status { get; private set; }
        internal bool Active { get { return active; } }
        internal int LastError { get; private set; }

        internal void SetActive(bool value)
        {
            active = value;
            LastError = 0;
            nextDeviceCheck = 0;
            Status = value ? MicrophoneStatus.Looking : MicrophoneStatus.Paused;
            if (!value)
                ReleaseAudio();
        }

        internal void Check()
        {
            if (!active)
                return;

            long now = clock.ElapsedMilliseconds;
            try
            {
                if (now >= nextDeviceCheck)
                {
                    nextDeviceCheck = now + DeviceCheckInterval;
                    FindDefaultMicrophone();
                }

                if (endpoint == null)
                    return;

                float level;
                endpoint.GetMasterVolumeLevelScalar(out level);
                if (level < 1.0f)
                {
                    endpoint.SetMasterVolumeLevelScalar(1.0f, IntPtr.Zero);
                    endpoint.GetMasterVolumeLevelScalar(out level);
                }

                Status = level >= 1.0f ? MicrophoneStatus.Locked : MicrophoneStatus.Unavailable;
                LastError = 0;
            }
            catch (COMException error)
            {
                ReleaseAudio();
                nextDeviceCheck = now + DeviceCheckInterval;
                Status = error.ErrorCode == DeviceNotFound
                    ? MicrophoneStatus.NoDevice
                    : MicrophoneStatus.Unavailable;
                LastError = error.ErrorCode;
            }
            catch (UnauthorizedAccessException error)
            {
                ReleaseAudio();
                nextDeviceCheck = now + DeviceCheckInterval;
                Status = MicrophoneStatus.Unavailable;
                LastError = error.HResult;
            }
        }

        private void FindDefaultMicrophone()
        {
            if (enumerator == null)
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();

            IMMDevice device;
            enumerator.GetDefaultAudioEndpoint(Capture, ConsoleRole, out device);

            try
            {
                string id;
                device.GetId(out id);
                if (endpoint != null && id == endpointId)
                    return;

                if (endpoint != null)
                {
                    Marshal.ReleaseComObject(endpoint);
                    endpoint = null;
                }

                Guid interfaceId = typeof(IAudioEndpointVolume).GUID;
                object volume;
                device.Activate(ref interfaceId, AllComContexts, IntPtr.Zero, out volume);
                endpoint = (IAudioEndpointVolume)volume;
                endpointId = id;
            }
            finally
            {
                Marshal.ReleaseComObject(device);
            }
        }

        private void ReleaseAudio()
        {
            if (endpoint != null)
            {
                Marshal.ReleaseComObject(endpoint);
                endpoint = null;
            }

            if (enumerator != null)
            {
                Marshal.ReleaseComObject(enumerator);
                enumerator = null;
            }

            endpointId = null;
        }

        public void Dispose()
        {
            ReleaseAudio();
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumerator
    {
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        // Keep the native vtable order, including methods Fix Mic does not call.
        void EnumAudioEndpoints(int dataFlow, uint stateMask, out IntPtr devices);
        void GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        void Activate(ref Guid interfaceId, int context, IntPtr activationParameters,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        void OpenPropertyStore(int accessMode, out IntPtr properties);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(IntPtr callback);
        void UnregisterControlChangeNotify(IntPtr callback);
        void GetChannelCount(out uint channelCount);
        void SetMasterVolumeLevel(float decibels, IntPtr eventContext);
        void SetMasterVolumeLevelScalar(float level, IntPtr eventContext);
        void GetMasterVolumeLevel(out float decibels);
        void GetMasterVolumeLevelScalar(out float level);
    }
}
