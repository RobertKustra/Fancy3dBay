using System.Security.Cryptography;
using Fancy3DBay.Infrastructure.Storage;

namespace Fancy3DBay.Infrastructure.Tests;

public sealed class PvcFileStorageTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"fancy3dbay-{Guid.NewGuid():N}");

    private PvcFileStorage Storage => new(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Saved_file_can_be_read_back_with_size_and_hash()
    {
        byte[] data = [.. Enumerable.Range(0, 250_000).Select(i => (byte)i)];

        var stored = await Storage.SaveAsync("models/abc123", new MemoryStream(data), Ct);

        Assert.Equal(data.Length, stored.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(data)), stored.Sha256);

        await using var read = await Storage.OpenReadAsync("models/abc123", Ct);
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy, Ct);
        Assert.Equal(data, copy.ToArray());
    }

    [Fact]
    public async Task Existing_key_is_never_overwritten()
    {
        await Storage.SaveAsync("models/abc123", new MemoryStream([1]), Ct);

        await Assert.ThrowsAsync<IOException>(() =>
            Storage.SaveAsync("models/abc123", new MemoryStream([2]), Ct));
    }

    [Fact]
    public async Task Failed_upload_leaves_no_files_behind()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Storage.SaveAsync("models/broken", new FailingStream(), Ct));

        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Delete_removes_the_file_and_tolerates_missing_ones()
    {
        await Storage.SaveAsync("models/abc123", new MemoryStream([1]), Ct);

        await Storage.DeleteAsync("models/abc123", Ct);
        await Storage.DeleteAsync("models/abc123", Ct);
        await Storage.DeleteAsync("models/never-existed", Ct);

        await Assert.ThrowsAsync<FileNotFoundException>(() => Storage.OpenReadAsync("models/abc123", Ct));
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("models/../../escape")]
    [InlineData("/etc/passwd")]
    [InlineData("models\\abc")]
    [InlineData("")]
    public async Task Keys_that_could_leave_the_root_are_refused(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Storage.SaveAsync(key, new MemoryStream([1]), Ct));
    }

    private sealed class FailingStream : Stream
    {
        private bool _first = true;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (!_first)
            {
                throw new InvalidOperationException("connection lost");
            }

            _first = false;
            buffer[offset] = 1;
            return 1;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
