// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

namespace Touki.Collections;

[TestClass]
public class ArrayBackedListTests
{
    /// <summary>
    ///  Concrete implementation of ArrayBackedList for testing
    /// </summary>
    private class TestArrayBackedList<T> : ArrayBackedList<T> where T : notnull
    {
        public TestArrayBackedList() : base([]) { }

        public TestArrayBackedList(T[] backingArray) : base(backingArray) { }

        public Action? OnGetNewArray { get; set; }

        public T[]? LastNewArray { get; private set; }

        public List<T[]> ReturnedArrays { get; } = [];

        protected override T[] GetNewArray(int miminumCapacity)
        {
            LastNewArray = new T[miminumCapacity];
            OnGetNewArray?.Invoke();
            return LastNewArray;
        }

        protected override void ReturnArray(T[] array) => ReturnedArrays.Add(array);
    }

    [TestMethod]
    public void Add_MultipleItems_IncrementsCount()
    {
        using TestArrayBackedList<int> list = new();
        for (int i = 0; i < 100; i++)
        {
            list.Add(i);
        }

        list.Count.Should().Be(100);
        for (int i = 0; i < 100; i++)
        {
            list[i].Should().Be(i);
        }
    }

    [TestMethod]
    public void Add_NullItem_ThrowsArgumentNullException()
    {
        using TestArrayBackedList<string> list = new();
        // Intentionally pass null to exercise item validation.
    #pragma warning disable CS8625
        Action act = () => list.Add(item: null);
    #pragma warning restore CS8625
        act.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void Add_SingleItem_IncrementsCount()
    {
        using TestArrayBackedList<int> list = new()
        {
            42
        };

        list.Should().ContainSingle();
        list[0].Should().Be(42);
        list.Empty.Should().BeFalse();
    }

    [TestMethod]
    public void Clear_RemovesAllItems()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        list.Clear();

        list.Should().BeEmpty();
        list.Empty.Should().BeTrue();
        list.Count.Should().Be(0);
    }

    [TestMethod]
    public void Constructor_WithEmptyArray_InitializesCorrectly()
    {
        using TestArrayBackedList<int> list = new();

        list.Should().BeEmpty();
        list.Empty.Should().BeTrue();
        list.Count.Should().Be(0);
    }

    [TestMethod]
    public void Constructor_WithInitialItems_InitializesCorrectly()
    {
        using TestArrayBackedList<int> list = new([1, 2, 3]);

        list.Count.Should().Be(0); // Initial array doesn't add items
        list.Empty.Should().BeTrue();
    }

    [TestMethod]
    public void Constructor_WithNullArray_ThrowsArgumentNullException()
    {
        // Intentionally pass null to exercise array validation.
    #pragma warning disable CS8625
        Action act = () => new TestArrayBackedList<int>(backingArray: null);
    #pragma warning restore CS8625
        act.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void Contains_ExistingItem_ReturnsTrue()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        list.Should().Contain(2);
        list.Contains(2).Should().BeTrue();
    }

    [TestMethod]
    public void Contains_NonExistingItem_ReturnsFalse()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            3
        };

        list.Should().NotContain(2);
        list.Contains(2).Should().BeFalse();
    }

    [TestMethod]
    public void CopyTo_CopiesAllElements()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        int[] array = new int[5];
        list.CopyTo(array, 1);

        array[0].Should().Be(0);
        array[1].Should().Be(1);
        array[2].Should().Be(2);
        array[3].Should().Be(3);
        array[4].Should().Be(0);
    }

    [TestMethod]
    public void CopyTo_GenericArray_CopiesAllElements()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        Array array = new int[5];
        list.CopyTo(array, 1);

        array.GetValue(0).Should().Be(0);
        array.GetValue(1).Should().Be(1);
        array.GetValue(2).Should().Be(2);
        array.GetValue(3).Should().Be(3);
        array.GetValue(4).Should().Be(0);
    }

    [TestMethod]
    public void CopyTo_GenericArrayWithInvalidRank_ThrowsArgumentException()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        Array array = new int[2, 2];
        Action act = () => list.CopyTo(array, 0);
        act.Should().Throw<ArgumentException>();
    }

    [TestMethod]
    public void CopyTo_WithRangeParameters_CopiesCorrectElements()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3,
            4
        };

        int[] array = new int[3];
        list.CopyTo(1, array, 0, 2);

        array[0].Should().Be(2);
        array[1].Should().Be(3);
        array[2].Should().Be(0);
    }

    [TestMethod]
    public void CopyTo_RangeExceedsCount_ThrowsWithoutCopying()
    {
        using TestArrayBackedList<int> list = new(new int[4]) { 1, 2 };
        int[] destination = [9, 9];

        Action copy = () => list.CopyTo(index: 1, destination, arrayIndex: 0, count: 2);

        copy.Should().Throw<ArgumentException>();
        destination.Should().Equal(9, 9);
    }

    [TestMethod]
    public void CopyTo_EmptyRangeAtCount_LeavesDestinationUnchanged()
    {
        using TestArrayBackedList<int> list = new(new int[4]) { 1, 2 };
        int[] destination = [9];

        list.CopyTo(index: list.Count, destination, arrayIndex: destination.Length, count: 0);

        destination.Should().Equal(9);
    }

    [TestMethod]
    public void Dispose_ClearsArrayAndCount()
    {
        TestArrayBackedList<int> list = new()
        {
            1,
            2
        };

        list.Dispose();

        list.Count.Should().Be(0);
        list.Empty.Should().BeTrue();
    }

    [TestMethod]
    public void Dispose_WhileEnumerating_ThrowsInvalidOperationException()
    {
        TestArrayBackedList<int> list = new() { 1, 2 };
        list.ReturnedArrays.Clear();

        foreach (int item in list)
        {
            Action dispose = list.Dispose;
            dispose.Should().Throw<InvalidOperationException>();
            break;
        }

        list.ReturnedArrays.Should().BeEmpty();
    }

    [TestMethod]
    public void Add_GrowthWhileEnumerating_ThrowsInvalidOperationException()
    {
        using TestArrayBackedList<int> list = new() { 1 };
        while (list.Count < list.EnsureCapacity(1))
        {
            list.Add(list.Count + 1);
        }

        list.ReturnedArrays.Clear();

        foreach (int item in list)
        {
            Action add = () => list.Add(99);
            add.Should().Throw<InvalidOperationException>();
            break;
        }

        list.ReturnedArrays.Should().BeEmpty();
    }

    [TestMethod]
    public void EnsureCapacity_DisposedDuringGrowth_ReturnsEachArrayOnceAndThrows()
    {
        TestArrayBackedList<int> list = new() { 1 };
        int[]? original = list.LastNewArray;
        original.Should().NotBeNull();
        list.OnGetNewArray = list.Dispose;

        Action grow = () => list.EnsureCapacity(original.Length + 1);

        grow.Should().Throw<InvalidOperationException>();
        list.ReturnedArrays.Should().HaveCount(2);
        list.ReturnedArrays.Should().ContainSingle(array => ReferenceEquals(array, original));
        list.ReturnedArrays.Should().ContainSingle(array => ReferenceEquals(array, list.LastNewArray));
    }

    [TestMethod]
    public void EnsureCapacity_DisposedDuringGrowthOfEmptyList_ReturnsNewArrayAndThrowsObjectDisposedException()
    {
        TestArrayBackedList<int> list = new();
        list.OnGetNewArray = list.Dispose;

        Action grow = () => list.EnsureCapacity(4);

        grow.Should().Throw<ObjectDisposedException>();
        list.ReturnedArrays.Should().ContainSingle().Which.Should().BeSameAs(list.LastNewArray);
    }

    [TestMethod]
    public void EnsureCapacity_GrowsCapacity()
    {
        using TestArrayBackedList<int> list = new();
        for (int i = 0; i < 5; i++)
        {
            list.Add(i);
        }

        int newCapacity = list.EnsureCapacity(20);
        newCapacity.Should().BeGreaterThanOrEqualTo(20);

        // Verify we can add more items
        for (int i = 5; i < 15; i++)
        {
            list.Add(i);
        }

        list.Count.Should().Be(15);
    }

    [TestMethod]
    public void EnsureCapacity_NegativeOrZeroCapacity_ThrowsArgumentOutOfRangeException()
    {
        using TestArrayBackedList<int> list = new();

        Action actNegative = () => list.EnsureCapacity(-1);
        actNegative.Should().Throw<ArgumentOutOfRangeException>();

        Action actZero = () => list.EnsureCapacity(0);
        actZero.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void Enumeration_WorksCorrectly()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        int index = 0;
        foreach (int item in list)
        {
            item.Should().Be(index + 1);
            index++;
        }

        index.Should().Be(3);
    }

    [TestMethod]
    public void Indexer_GetWithInvalidIndex_ThrowsArgumentOutOfRangeException()
    {
        using TestArrayBackedList<int> list = new()
        {
            42
        };

        Action actNegative = () => _ = list[-1];
        actNegative.Should().Throw<ArgumentOutOfRangeException>();

        Action actTooLarge = () => _ = list[1];
        actTooLarge.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void Indexer_SetWithInvalidIndex_ThrowsArgumentOutOfRangeException()
    {
        using TestArrayBackedList<int> list = new()
        {
            42
        };

        Action actNegative = () => list[-1] = 10;
        actNegative.Should().Throw<ArgumentOutOfRangeException>();

        Action actTooLarge = () => list[1] = 10;
        actTooLarge.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void IndexOf_EmptyList_ReturnsNegativeOne()
    {
        using TestArrayBackedList<int> list = new();
        list.IndexOf(1).Should().Be(-1);
    }

    [TestMethod]
    public void IndexOf_ExistingItem_ReturnsIndex()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        list.IndexOf(2).Should().Be(1);
    }

    [TestMethod]
    public void IndexOf_NonExistingItem_ReturnsNegativeOne()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            3
        };

        list.IndexOf(2).Should().Be(-1);
    }

    [TestMethod]
    public void Insert_AtValidPositions_ShiftsItems()
    {
        using TestArrayBackedList<int> list = new()
        {
            3
        };

        list.Insert(0, 1);
        list.Insert(1, 2);

        list.Count.Should().Be(3);
        list[0].Should().Be(1);
        list[1].Should().Be(2);
        list[2].Should().Be(3);
    }

    [TestMethod]
    public void Insert_NullItem_ThrowsArgumentNullException()
    {
        using TestArrayBackedList<string> list = new()
        {
            "test"
        };

        // Intentionally pass null to exercise item validation.
    #pragma warning disable CS8625
        Action act = () => list.Insert(0, item: null);
    #pragma warning restore CS8625
        act.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void Insert_WithInvalidIndex_ThrowsArgumentOutOfRangeException()
    {
        using TestArrayBackedList<int> list = new()
        {
            1
        };

        Action actNegative = () => list.Insert(-1, 0);
        actNegative.Should().Throw<ArgumentOutOfRangeException>();

        Action actTooLarge = () => list.Insert(2, 0);
        actTooLarge.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void Remove_ExistingItem_RemovesAndReturnsTrue()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        bool result = list.Remove(2);

        result.Should().BeTrue();
        list.Count.Should().Be(2);
        list[0].Should().Be(1);
        list[1].Should().Be(3);
    }

    [TestMethod]
    public void Remove_NonExistingItem_ReturnsFalse()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            3
        };

        bool result = list.Remove(2);

        result.Should().BeFalse();
        list.Count.Should().Be(2);
    }

    [TestMethod]
    public void RemoveAll_AllMatchingItems_ClearsList()
    {
        using TestArrayBackedList<int> list = new()
        {
            2,
            4,
            6
        };

        int removedCount = list.RemoveAll(i => i % 2 == 0);

        removedCount.Should().Be(3);
        list.Should().BeEmpty();
    }

    [TestMethod]
    public void RemoveAll_NoMatchingItems_DoesNothing()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            3,
            5
        };

        int removedCount = list.RemoveAll(i => i % 2 == 0);

        removedCount.Should().Be(0);
        list.Count.Should().Be(3);
        list.Should().Equal([1, 3, 5]);
    }

    [TestMethod]
    public void RemoveAll_NullMatch_ThrowsArgumentNullException()
    {
        using TestArrayBackedList<int> list = new();
        // Intentionally pass null to exercise predicate validation.
    #pragma warning disable CS8625
        Action act = () => list.RemoveAll(match: null);
    #pragma warning restore CS8625
        act.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void RemoveAll_RemovesMatchingItems()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3,
            4,
            5
        };

        int removedCount = list.RemoveAll(i => i % 2 == 0);

        removedCount.Should().Be(2);
        list.Count.Should().Be(3);
        list.Should().Equal([1, 3, 5]);
    }

    [TestMethod]
    public void RemoveAt_InvalidIndex_ThrowsArgumentOutOfRangeException()
    {
        using TestArrayBackedList<int> list = new()
        {
            1
        };

        Action actNegative = () => list.RemoveAt(-1);
        actNegative.Should().Throw<ArgumentOutOfRangeException>();

        Action actTooLarge = () => list.RemoveAt(1);
        actTooLarge.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void RemoveAt_ValidIndex_RemovesItem()
    {
        using TestArrayBackedList<int> list = new()
        {
            1,
            2,
            3
        };

        list.RemoveAt(1);

        list.Count.Should().Be(2);
        list[0].Should().Be(1);
        list[1].Should().Be(3);
    }

    [TestMethod]
    public void UnsafeValues_CanBeModified()
    {
        using TestArrayBackedList<int> list = new() { 1, 2, 3 };
        Span<int> values = list.UnsafeValues;
        values[1] = 42;
        list[1].Should().Be(42);
    }

    [TestMethod]
    public void UnsafeValues_EmptyList_ReturnsEmptySpan()
    {
        using TestArrayBackedList<int> list = new();
        list.UnsafeValues.IsEmpty.Should().BeTrue();
    }

    [TestMethod]
    public void Values_EmptyList_ReturnsEmptySpan()
    {
        using TestArrayBackedList<int> list = new();
        list.Values.IsEmpty.Should().BeTrue();
    }

    [TestMethod]
    public void Values_ReturnsCorrectData()
    {
        using TestArrayBackedList<int> list = new() { 1, 2, 3 };
        ReadOnlySpan<int> values = list.Values;
        values.Length.Should().Be(3);
        values.ToArray().Should().Equal([1, 2, 3]);
    }
}
