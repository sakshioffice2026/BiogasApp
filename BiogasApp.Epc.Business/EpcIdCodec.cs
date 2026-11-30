namespace BiogasApp.Epc.Business;

public static class EpcIdCodec
{
    private static readonly byte[] Marker = { (byte)'E', (byte)'P', (byte)'C', (byte)'I', (byte)'D', 0, 0, 0 };

    public static Guid Encode(long id)
    {
        if (id <= 0) return Guid.Empty;

        var bytes = new byte[16];
        BitConverter.GetBytes(id).CopyTo(bytes, 0);
        Marker.CopyTo(bytes, 8);
        return new Guid(bytes);
    }

    public static bool IsEpcId(Guid value)
    {
        if (value == Guid.Empty) return false;

        var bytes = value.ToByteArray();
        return bytes.AsSpan(8, 8).SequenceEqual(Marker) && BitConverter.ToInt64(bytes, 0) > 0;
    }

    public static bool TryDecode(Guid value, out long id)
    {
        id = 0;
        if (!IsEpcId(value)) return false;

        id = BitConverter.ToInt64(value.ToByteArray(), 0);
        return true;
    }

    public static long Decode(Guid value) => TryDecode(value, out var id) ? id : 0;

    public static Guid? EncodeOrNull(long? id) => id is > 0 ? Encode(id.Value) : null;

    public static long? DecodeOrNull(Guid? value) =>
        value.HasValue && TryDecode(value.Value, out var id) ? id : null;
}
