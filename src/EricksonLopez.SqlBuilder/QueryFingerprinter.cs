// Copyright © Erickson Lopez. MIT License.
using System;
using System.Security.Cryptography;
using System.Text;
using EricksonLopez.SqlBuilder.Abstractions;

namespace EricksonLopez.SqlBuilder;

internal sealed class QueryFingerprinter : IQueryFingerprinter, IDisposable
{
    private readonly IncrementalHash _hasher;

    /// <summary>
    /// Initializes a new instance of the <see cref="QueryFingerprinter"/> class.
    /// </summary>
    public QueryFingerprinter()
    {
        _hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    }

    /// <summary>
    /// Contributes the specified string value to the cryptographic hash.
    /// </summary>
    /// <param name="value">The string value to include in the fingerprint calculation.</param>
    public void Contribute(string? value)
    {
        if (value == null)
        {
            ReadOnlySpan<byte> nullTag = stackalloc byte[1] { 0x01 };
            _hasher.AppendData(nullTag);
            return;
        }

        int byteCount = Encoding.UTF8.GetByteCount(value);
        Span<byte> header = stackalloc byte[5];
        header[0] = 0x02;
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(header.Slice(1), byteCount);
        _hasher.AppendData(header);

        if (byteCount <= 256)
        {
            Span<byte> utf8Buf = stackalloc byte[byteCount];
            Encoding.UTF8.GetBytes(value.AsSpan(), utf8Buf);
            _hasher.AppendData(utf8Buf);
        }
        else
        {
            byte[] rented = System.Buffers.ArrayPool<byte>.Shared.Rent(byteCount);
            try
            {
                int written = Encoding.UTF8.GetBytes(value.AsSpan(), rented);
                _hasher.AppendData(rented.AsSpan(0, written));
            }
            finally
            {
                System.Buffers.ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }

    /// <summary>
    /// Contributes the specified integer value to the cryptographic hash.
    /// </summary>
    /// <param name="value">The integer value to include in the fingerprint calculation.</param>
    public void Contribute(int value)
    {
        Span<byte> buf = stackalloc byte[5];
        buf[0] = 0x03;
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buf.Slice(1), value);
        _hasher.AppendData(buf);
    }

    /// <summary>
    /// Contributes the specified boolean value to the cryptographic hash.
    /// </summary>
    /// <param name="value">The boolean value to include in the fingerprint calculation.</param>
    public void Contribute(bool value)
    {
        ReadOnlySpan<byte> buf = stackalloc byte[2] { 0x04, value ? (byte)1 : (byte)0 };
        _hasher.AppendData(buf);
    }

    /// <summary>
    /// Contributes the specified type's full name to the cryptographic hash.
    /// </summary>
    /// <param name="type">The type to include in the fingerprint calculation.</param>
    public void Contribute(Type? type)
    {
        ReadOnlySpan<byte> typeTag = stackalloc byte[1] { 0x05 };
        _hasher.AppendData(typeTag);
        Contribute(type?.FullName);
    }

    /// <summary>
    /// Computes the final cryptographic hash representing the query's structural shape and resets the hasher state.
    /// </summary>
    /// <returns>A lower-case hexadecimal string representation of the computed hash.</returns>
    public string GetFingerprint()
    {
        var hashBytes = _hasher.GetHashAndReset();
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    /// <summary>
    /// Releases the cryptographic resources used by this instance.
    /// </summary>
    public void Dispose()
    {
        _hasher.Dispose();
    }
}
