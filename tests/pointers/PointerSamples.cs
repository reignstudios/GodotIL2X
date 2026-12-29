using System;
using System.Runtime.InteropServices;
using Godot;

// The classes of the pointers test: classes of the engine whose virtual methods get a
// pointer to memory of the engine. A method that takes one is "unsafe" in C#.

/// <summary>An audio stream written in C#: its playback makes the samples.</summary>
public partial class RampStream : AudioStream
{
    public override AudioStreamPlayback _InstantiatePlayback() => new RampPlayback();

    public override string _GetStreamName() => "ramp";

    public override double _GetLength() => 0.0;
}

/// <summary>Makes a ramp: frame n has n/100 on the left and -n/100 on the right.</summary>
public partial class RampPlayback : AudioStreamPlayback
{
    private bool _playing;
    private int _position;

    public int MixCalls;

    public override void _Start(double fromPos)
    {
        _playing = true;
        _position = (int)fromPos;
    }

    public override void _Stop() { _playing = false; }

    public override bool _IsPlaying() => _playing;

    /// <summary>The engine gives the buffer to fill and says how many frames it has room for.</summary>
    public override unsafe int _Mix(AudioFrame* buffer, float rateScale, int frames)
    {
        MixCalls++;
        var samples = new Span<AudioFrame>(buffer, frames);
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i].Left = _position / 100f;
            samples[i].Right = -_position / 100f;
            _position++;
        }
        return frames;
    }
}

/// <summary>A stream of bytes kept in memory: what is put in comes out again, in that order.</summary>
public partial class MemoryPeer : StreamPeerExtension
{
    private byte[] _bytes = new byte[16];
    private int _read;
    private int _written;

    public int PutCalls;
    public int GetCalls;

    public override unsafe Error _PutData(byte* data, int bytes, int* rSent)
    {
        PutCalls++;
        if (_written + bytes > _bytes.Length)
        {
            System.Array.Resize(ref _bytes, Math.Max(_bytes.Length * 2, _written + bytes));
        }
        new ReadOnlySpan<byte>(data, bytes).CopyTo(new Span<byte>(_bytes, _written, bytes));
        _written += bytes;
        *rSent = bytes;
        return Error.Ok;
    }

    public override unsafe Error _PutPartialData(byte* data, int bytes, int* rSent) => _PutData(data, bytes, rSent);

    public override unsafe Error _GetData(byte* rBuffer, int rBytes, int* rReceived)
    {
        GetCalls++;
        int count = Math.Min(rBytes, _written - _read);
        new ReadOnlySpan<byte>(_bytes, _read, count).CopyTo(new Span<byte>(rBuffer, rBytes));
        _read += count;
        *rReceived = count;
        return count == rBytes ? Error.Ok : Error.FileEof;
    }

    public override unsafe Error _GetPartialData(byte* rBuffer, int rBytes, int* rReceived)
    {
        _GetData(rBuffer, rBytes, rReceived);
        return Error.Ok;
    }

    public override int _GetAvailableBytes() => _written - _read;
}

/// <summary>
/// Packets kept in memory, one at a time. The engine reads a packet from memory that this
/// object gives it, and that memory has to stay where it is after the method has returned:
/// so it is memory outside the collector, given back when the object goes.
/// </summary>
public unsafe partial class MemoryPackets : PacketPeerExtension
{
    private const int Room = 4096;

    private byte* _packet;
    private int _size = -1;

    public int PutCalls;
    public int GetCalls;

    public override Error _PutPacket(byte* buffer, int bufferSize)
    {
        PutCalls++;
        if (bufferSize > Room)
        {
            return Error.OutOfMemory;
        }
        if (_packet == null)
        {
            _packet = (byte*)NativeMemory.Alloc(Room);
        }
        new ReadOnlySpan<byte>(buffer, bufferSize).CopyTo(new Span<byte>(_packet, Room));
        _size = bufferSize;
        return Error.Ok;
    }

    public override Error _GetPacket(byte** rBuffer, int* rBufferSize)
    {
        GetCalls++;
        if (_size < 0)
        {
            *rBufferSize = 0;
            return Error.Unavailable;
        }
        *rBuffer = _packet;
        *rBufferSize = _size;
        _size = -1;
        return Error.Ok;
    }

    public override int _GetAvailablePacketCount() => _size < 0 ? 0 : 1;

    public override int _GetMaxPacketSize() => Room;

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete && _packet != null)
        {
            NativeMemory.Free(_packet);
            _packet = null;
        }
    }
}

/// <summary>
/// A space of a physics engine written in C#, as far as a ray goes: every ray hits the
/// plane y = 0 below its start. The engine gives a struct of its own to fill.
/// </summary>
public partial class FlatSpace : PhysicsDirectSpaceState3DExtension
{
    public GodotObject? Ground;
    public Rid Body;

    public override unsafe bool _IntersectRay(Vector3 from, Vector3 to, uint collisionMask, bool collideWithBodies, bool collideWithAreas, bool hitFromInside, bool hitBackFaces, bool pickRay, PhysicsServer3DExtensionRayResult* rResult)
    {
        if (from.Y <= 0f || to.Y > 0f)
        {
            return false;
        }
        float t = from.Y / (from.Y - to.Y);
        rResult->Position = from + (to - from) * t;
        rResult->Normal = Vector3.Up;
        rResult->Rid = Body;
        rResult->Shape = (int)collisionMask;
        rResult->FaceIndex = pickRay ? 1 : 12;
        if (Ground != null)
        {
            rResult->ColliderId.Id = Ground.GetInstanceId();
            rResult->Collider = Ground.NativeInstance;
        }
        else
        {
            rResult->ColliderId.Id = 0UL;
            rResult->Collider = 0;
        }
        return true;
    }
}
