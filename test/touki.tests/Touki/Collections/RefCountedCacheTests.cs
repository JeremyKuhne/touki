// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

namespace Touki.Collections;

[TestClass]
public class RefCountedCacheTests
{
    private class TestCache : RefCountedCache<string, string, string>
    {
        public TestCache(int softLimit = 20, int hardLimit = 40) : base(softLimit, hardLimit)
        {
        }

        protected override CacheEntry CreateEntry(string key, bool cached)
        {
            return new TestCacheEntry(key, cached);
        }

        protected override bool IsMatch(string key, CacheEntry entry)
        {
            return key == entry.Data;
        }

        public int Count => this.TestAccessor.Dynamic._list.Count;
    }

    private class TestCacheEntry : RefCountedCache<string, string, string>.CacheEntry
    {
        public TestCacheEntry(string data, bool cached) : base(data, cached)
        {
        }

        public override string Object => Data;
    }

    private sealed class NullableDataCache : RefCountedCache<string, string?, string>
    {
        protected override CacheEntry CreateEntry(string key, bool cached) => new NullableDataCacheEntry(cached);

        protected override bool IsMatch(string key, CacheEntry entry) => entry.Data is null;

        private sealed class NullableDataCacheEntry(bool cached) : CacheEntry(data: null, cached)
        {
            public override string Object => "value";
        }
    }

    private class DisposableTestCache : RefCountedCache<DisposableValue, DisposableValue, string>
    {
        public DisposableTestCache(int softLimit = 20, int hardLimit = 40) : base(softLimit, hardLimit)
        {
        }

        protected override CacheEntry CreateEntry(string key, bool cached)
        {
            return new DisposableTestCacheEntry(new DisposableValue(key), cached);
        }

        protected override bool IsMatch(string key, CacheEntry entry)
        {
            return key == entry.Data.Value;
        }
    }

    private class DisposableTestCacheEntry : RefCountedCache<DisposableValue, DisposableValue, string>.CacheEntry
    {
        public DisposableTestCacheEntry(DisposableValue data, bool cached) : base(data, cached)
        {
        }

        public override DisposableValue Object => Data;
    }

    private class DisposableValue : IDisposable
    {
        private readonly Exception? _disposeException;

        public string Value { get; }
        public int DisposeCount { get; private set; }

        public bool IsDisposed => DisposeCount != 0;

        public DisposableValue(string value, Exception? disposeException = null)
        {
            Value = value;
            _disposeException = disposeException;
        }

        public void Dispose()
        {
            DisposeCount++;
            if (_disposeException is not null)
            {
                throw _disposeException;
            }
        }
    }

    private sealed class DisposalTrackingCache(
        Exception firstDisposeException,
        Exception secondDisposeException)
        : RefCountedCache<DisposableValue, DisposableValue, string>
    {
        internal Dictionary<string, DisposableValue> Values { get; } = [with(StringComparer.Ordinal)];

        internal int Count => this.TestAccessor.Dynamic._list.Count;

        protected override CacheEntry CreateEntry(string key, bool cached)
        {
            DisposableValue value = new(
                key,
                key switch
                {
                    "first" => firstDisposeException,
                    "second" => secondDisposeException,
                    _ => null
                });

            Values.Add(key, value);
            return new DisposableTestCacheEntry(value, cached);
        }

        protected override bool IsMatch(string key, CacheEntry entry) => key == entry.Data.Value;
    }

    private sealed class DistinctDisposableTestCacheEntry(
        DisposableValue data,
        DisposableValue @object)
        : RefCountedCache<DisposableValue, DisposableValue, string>.CacheEntry(data, cached: false)
    {
        public override DisposableValue Object => @object;
    }

    [TestMethod]
    public void Constructor_ValidParameters_CreatesCache()
    {
        TestCache cache = new(10, 20);
        cache.Should().NotBeNull();
        cache.Count.Should().Be(0);
    }

    [TestMethod]
    public void Constructor_DefaultParameters_CreatesCache()
    {
        TestCache cache = new();
        cache.Should().NotBeNull();
        cache.Count.Should().Be(0);
    }

    [TestMethod]
    public void GetEntry_NullKey_ThrowsArgumentNullException()
    {
        TestCache cache = new();
        // Intentionally pass null to exercise key validation.
    #pragma warning disable CS8625
        Action action = () => cache.GetEntry(key: null);
    #pragma warning restore CS8625
        action.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void GetEntry_NewKey_CreatesEntry()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        entry.Should().NotBeNull();
        entry.Data.Should().Be("test");
        entry.Object.Should().Be("test");
        entry.RefCount.Should().Be(0);
        cache.Count.Should().Be(1);
    }

    [TestMethod]
    public void GetEntry_ExistingKey_ReturnsSameEntry()
    {
        TestCache cache = new();
        var entry1 = cache.GetEntry("test");
        var entry2 = cache.GetEntry("test");

        entry1.Should().BeSameAs(entry2);
        cache.Count.Should().Be(1);
    }

    [TestMethod]
    public void GetEntry_MultipleKeys_CreatesMultipleEntries()
    {
        TestCache cache = new();
        var entry1 = cache.GetEntry("test1");
        var entry2 = cache.GetEntry("test2");

        entry1.Should().NotBeSameAs(entry2);
        entry1.Data.Should().Be("test1");
        entry2.Data.Should().Be("test2");
        cache.Count.Should().Be(2);
    }

    [TestMethod]
    public void GetEntry_AfterDispose_ThrowsWithoutCreatingEntry()
    {
        TestCache cache = new();
        cache.Dispose();

        Action action = () => cache.GetEntry("test");

        action.Should().Throw<ObjectDisposedException>();
        cache.Count.Should().Be(0);
    }

    [TestMethod]
    public void CacheEntry_AddRef_IncrementsRefCount()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        entry.RefCount.Should().Be(0);
        entry.AddRef();
        entry.RefCount.Should().Be(1);
        entry.AddRef();
        entry.RefCount.Should().Be(2);
    }

    [TestMethod]
    public void CacheEntry_RemoveRef_DecrementsRefCount()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        entry.AddRef();
        entry.AddRef();
        entry.RefCount.Should().Be(2);

        entry.RemoveRef();
        entry.RefCount.Should().Be(1);
        entry.RemoveRef();
        entry.RefCount.Should().Be(0);
    }

    [TestMethod]
    public void CacheEntry_CreateScope_AddsReference()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        entry.RefCount.Should().Be(0);
        using var scope = entry.CreateScope();
        entry.RefCount.Should().Be(1);
        scope.RefCount.Should().Be(1);
        scope.Object.Should().Be("test");
    }

    [TestMethod]
    public void Scope_Dispose_RemovesReference()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        entry.RefCount.Should().Be(0);

        {
            using var scope = entry.CreateScope();
            entry.RefCount.Should().Be(1);
        }

        entry.RefCount.Should().Be(0);
    }

    [TestMethod]
    public void Scope_ImplicitConversion_ReturnsObject()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        using var scope = entry.CreateScope();
        string value = scope;
        value.Should().Be("test");
    }

    [TestMethod]
    public void Scope_ImplicitConversion_DefaultScope_ThrowsInvalidOperationException()
    {
        using RefCountedCache<string, string, string>.Scope scope = default;
        InvalidOperationException? exception = null;

        try
        {
            string value = scope;
        }
        catch (InvalidOperationException caught)
        {
            exception = caught;
        }

        exception.Should().NotBeNull();
        exception.Message.Should().Be("The scope is the default, uninitialized value.");
    }

    [TestMethod]
    public void Scope_Object_DefaultScope_ThrowsInvalidOperationException()
    {
        using RefCountedCache<string, string, string>.Scope scope = default;
        InvalidOperationException? exception = null;

        try
        {
            _ = scope.Object;
        }
        catch (InvalidOperationException caught)
        {
            exception = caught;
        }

        exception.Should().NotBeNull();
        exception.Message.Should().Be("The scope is the default, uninitialized value.");
    }

    [TestMethod]
    public void Scope_Object_UncachedNullableObject_ReturnsNull()
    {
        using RefCountedCache<string?, string, string>.Scope scope = new(@object: null);

        scope.Object.Should().BeNull();
        string? value = scope;
        value.Should().BeNull();
    }

    [TestMethod]
    public void Scope_TryGetCacheData_ReturnsData()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        using var scope = entry.CreateScope();
        if (scope.TryGetCacheData(out string? data))
        {
            data.Length.Should().Be(4);
            data.Should().Be("test");
        }
        else
        {
            Assert.Fail("The cached scope should expose its entry data.");
        }
    }

    [TestMethod]
    public void TryGetCacheData_NullableCachedData_ReturnsTrueWithNull()
    {
        using NullableDataCache cache = new();
        RefCountedCache<string, string?, string>.CacheEntry entry = cache.GetEntry("test");
        using RefCountedCache<string, string?, string>.Scope scope = entry.CreateScope();

        scope.TryGetCacheData(out string? data).Should().BeTrue();
        data.Should().BeNull();
    }

    [TestMethod]
    public void Scope_UncachedObject_TryGetCacheDataReturnsFalse()
    {
        using RefCountedCache<string, string, string>.Scope scope = new("uncached");
        bool hasData = scope.TryGetCacheData(out string? data);

        hasData.Should().BeFalse();
        data.Should().BeNull();
        scope.RefCount.Should().Be(-1);
        scope.Object.Should().Be("uncached");
    }

    [TestMethod]
    public void Cache_SoftLimitReached_CleansUnreferencedEntries()
    {
        using TestCache cache = new(softLimit: 3, hardLimit: 5);

        // Add entries up to soft limit
        var entry1 = cache.GetEntry("test1");
        var entry2 = cache.GetEntry("test2");
        _ = cache.GetEntry("test3");
        cache.Count.Should().Be(3);

        // Add references to first two entries
        entry1.AddRef();
        entry2.AddRef();

        // Add another entry, should trigger cleanup of the one unreferenced entry
        _ = cache.GetEntry("test4");
        cache.Count.Should().Be(3);

        // Add another entry, should clean the most recent one
        _ = cache.GetEntry("test5");
        cache.Count.Should().Be(3);
    }

    [TestMethod]
    public void Cache_DefaultSoftLimit_AllEntriesReferenced_AllowsGrowth()
    {
        using TestCache cache = new();

        for (int i = 0; i < 20; i++)
        {
            cache.GetEntry($"test{i}").AddRef();
        }

        cache.Count.Should().Be(20);
        _ = cache.GetEntry("additional");
        cache.Count.Should().Be(21);
    }

    [TestMethod]
    public void Cache_HardLimitReached_DoesNotAddToCache()
    {
        using TestCache cache = new(softLimit: 2, hardLimit: 3);

        // Fill to hard limit
        var entry1 = cache.GetEntry("test1");
        var entry2 = cache.GetEntry("test2");

        // Add references to prevent cleanup
        entry1.AddRef();
        entry2.AddRef();

        var entry3 = cache.GetEntry("test3");
        cache.Count.Should().Be(3);

        // Add references to prevent cleanup
        entry3.AddRef();

        // This should create an uncached entry
        var entry4 = cache.GetEntry("test4");
        cache.Count.Should().Be(3); // Should not increase

        entry4.Should().NotBeNull();
        entry4.Data.Should().Be("test4");
    }

    [TestMethod]
    public void Cache_UncachedEntry_DisposesWhenUnreferenced()
    {
        DisposableTestCache cache = new(softLimit: 1, hardLimit: 1);

        // Fill cache
        var entry1 = cache.GetEntry("test1");
        entry1.AddRef(); // Keep it referenced

        // Create uncached entry (cache is full)
        var entry2 = cache.GetEntry("test2");
        DisposableValue value2 = entry2.Object;

        value2.IsDisposed.Should().BeFalse();

        // Add and remove reference - should dispose uncached entry
        entry2.AddRef();
        entry2.RemoveRef();

        value2.IsDisposed.Should().BeTrue();
    }

    [TestMethod]
    public void RemoveRef_UncachedEntryThenDispose_DisposesValueOnce()
    {
        using DisposableTestCache cache = new(softLimit: 1, hardLimit: 1);
        RefCountedCache<DisposableValue, DisposableValue, string>.CacheEntry cached = cache.GetEntry("cached");
        cached.AddRef();
        RefCountedCache<DisposableValue, DisposableValue, string>.CacheEntry uncached = cache.GetEntry("uncached");
        DisposableValue value = uncached.Object;

        uncached.AddRef();
        uncached.RemoveRef();
        uncached.Dispose();

        value.DisposeCount.Should().Be(1);
    }

    [TestMethod]
    public void Cache_Dispose_DisposesAllEntries()
    {
        DisposableTestCache cache = new();

        var entry1 = cache.GetEntry("test1");
        var entry2 = cache.GetEntry("test2");

        DisposableValue value1 = entry1.Object;
        DisposableValue value2 = entry2.Object;

        value1.IsDisposed.Should().BeFalse();
        value2.IsDisposed.Should().BeFalse();

        cache.Dispose();

        value1.IsDisposed.Should().BeTrue();
        value2.IsDisposed.Should().BeTrue();
    }

    [TestMethod]
    public void Dispose_EntriesThrow_DisposesAllEntriesAndPreservesFirstException()
    {
        InvalidOperationException firstException = new("first");
        ArgumentException secondException = new("second");
        DisposalTrackingCache cache = new(firstException, secondException);
        _ = cache.GetEntry("second");
        _ = cache.GetEntry("first");

        Action action = cache.Dispose;

        action.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(firstException);
        cache.Values["first"].DisposeCount.Should().Be(1);
        cache.Values["second"].DisposeCount.Should().Be(1);
        cache.Count.Should().Be(0);
    }

    [TestMethod]
    public void CacheEntry_Dispose_DisposesObjectAndData()
    {
        DisposableTestCache cache = new();
        var entry = cache.GetEntry("test");

        DisposableValue value = entry.Object;
        value.IsDisposed.Should().BeFalse();

        entry.Dispose();
        value.IsDisposed.Should().BeTrue();
    }

    [TestMethod]
    public void Dispose_ObjectAndDataThrow_DisposesBothAndPreservesObjectException()
    {
        InvalidOperationException objectException = new("object");
        ArgumentException dataException = new("data");
        DisposableValue data = new("data", dataException);
        DisposableValue @object = new("object", objectException);
        DistinctDisposableTestCacheEntry entry = new(data, @object);

        Action action = entry.Dispose;

        action.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(objectException);
        @object.DisposeCount.Should().Be(1);
        data.DisposeCount.Should().Be(1);
    }

    [TestMethod]
    public void Cache_MoveToFront_OptimizesAccess()
    {
        TestCache cache = new();

        // Create many entries to test move-to-front logic
        List<RefCountedCache<string, string, string>.CacheEntry> entries = [];
        for (int i = 0; i < 15; i++)
        {
            entries.Add(cache.GetEntry($"test{i}"));
        }

        // Access an entry that should be far in the list
        var lastEntry = cache.GetEntry("test14");
        lastEntry.Should().BeSameAs(entries[14]);

        // The entry should have been moved to front due to MoveToFront logic
        var firstAccess = cache.GetEntry("test14");
        firstAccess.Should().BeSameAs(lastEntry);
    }

    [TestMethod]
    public void Cache_MultipleScopes_TrackReferencesCorrectly()
    {
        TestCache cache = new();
        var entry = cache.GetEntry("test");

        entry.RefCount.Should().Be(0);

        {
            using var scope1 = entry.CreateScope();
            entry.RefCount.Should().Be(1);

            using var scope2 = entry.CreateScope();
            entry.RefCount.Should().Be(2);

            using var scope3 = entry.CreateScope();
            entry.RefCount.Should().Be(3);
        }

        // All scopes dispose automatically at end of using blocks
        // Final ref count should be 0
        entry.RefCount.Should().Be(0);
    }
}
