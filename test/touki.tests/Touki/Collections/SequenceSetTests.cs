// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

namespace Touki.Collections;

[TestClass]
public class SequenceSetTests
{
    [TestMethod]
    public void Constructor_NegativeCapacity_ThrowsArgumentOutOfRangeException()
    {
        Action act = () => new SequenceSet<int>(-1);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void Constructor_CapacityAtMaximum_IsAccepted()
    {
        using SequenceSet<int> set = new(int.MaxValue / 4);

        set.Count.Should().Be(0);
    }

    [TestMethod]
    public void Constructor_CapacityAboveMaximum_ThrowsArgumentOutOfRangeException()
    {
        Action act = () => new SequenceSet<int>((int.MaxValue / 4) + 1);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void Count_NewSet_IsZero()
    {
        using SequenceSet<int> set = new();
        set.Count.Should().Be(0);
    }

    [TestMethod]
    public void Contains_EmptySet_ReturnsFalse()
    {
        using SequenceSet<int> set = new();
        set.Contains([1, 2, 3]).Should().BeFalse();
    }

    [TestMethod]
    public void Add_NewSequence_ReturnsTrue()
    {
        using SequenceSet<int> set = new();
        set.Add([1, 2, 3]).Should().BeTrue();
        set.Count.Should().Be(1);
    }

    [TestMethod]
    public void Add_DuplicateSequence_ReturnsFalse()
    {
        using SequenceSet<int> set = new();
        set.Add([1, 2, 3]).Should().BeTrue();
        set.Add([1, 2, 3]).Should().BeFalse();
        set.Count.Should().Be(1);
    }

    [TestMethod]
    public void Add_DuplicateSequence_ReturnsSameHandle()
    {
        using SequenceSet<int> set = new();
        set.Add([1, 2, 3], out int first).Should().BeTrue();
        set.Add([1, 2, 3], out int second).Should().BeFalse();
        second.Should().Be(first);
    }

    [TestMethod]
    public void Add_SignedZeros_ReturnsSameHandle()
    {
        using SequenceSet<float> set = new();
        set.Add([0f], out int first).Should().BeTrue();

        set.Contains([-0f]).Should().BeTrue();
        set.Add([-0f], out int second).Should().BeFalse();

        second.Should().Be(first);
        set.Count.Should().Be(1);
    }

    [TestMethod]
    public void Add_EqualDecimalsWithDifferentScales_ReturnsSameHandle()
    {
        using SequenceSet<decimal> set = new();
        set.Add([1.0m], out int first).Should().BeTrue();

        set.Contains([1.00m]).Should().BeTrue();
        set.Add([1.00m], out int second).Should().BeFalse();

        second.Should().Be(first);
        set.Count.Should().Be(1);
    }

    [TestMethod]
    public void Add_DistinctSequences_ReturnDistinctHandles()
    {
        using SequenceSet<int> set = new();
        set.Add([1, 2, 3], out int first);
        set.Add([4, 5, 6], out int second);
        first.Should().NotBe(second);
        set.Count.Should().Be(2);
    }

    [TestMethod]
    public void Add_DifferentLengths_AreDistinct()
    {
        using SequenceSet<int> set = new();
        set.Add([1, 2]).Should().BeTrue();
        set.Add([1, 2, 3]).Should().BeTrue();
        set.Add([1]).Should().BeTrue();
        set.Count.Should().Be(3);
    }

    [TestMethod]
    public void Add_EmptySequence_IsInterned()
    {
        using SequenceSet<int> set = new();
        set.Add([]).Should().BeTrue();
        set.Add([]).Should().BeFalse();
        set.Count.Should().Be(1);
        set.Contains([]).Should().BeTrue();
    }

    [TestMethod]
    public void Contains_AddedSequence_ReturnsTrue()
    {
        using SequenceSet<int> set = new();
        set.Add([7, 8, 9]);
        set.Contains([7, 8, 9]).Should().BeTrue();
        set.Contains([7, 8]).Should().BeFalse();
        set.Contains([9, 8, 7]).Should().BeFalse();
    }

    [TestMethod]
    public void Indexer_ResolvesHandleToStoredSequence()
    {
        using SequenceSet<int> set = new();
        set.Add([10, 20, 30], out int handle);

        int[] expected = [10, 20, 30];
        set[handle].SequenceEqual(expected).Should().BeTrue();
    }

    [TestMethod]
    public void Indexer_OutOfRangeHandle_Throws()
    {
        using SequenceSet<int> set = new();
        set.Add([1]);

        Action act = () =>
        {
            ReadOnlySpan<int> span = set[5];
            _ = span.Length;
        };

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void Add_ManySequences_GrowsAndStaysCorrect()
    {
        using SequenceSet<int> set = new(minimumCapacity: 4);

        const int total = 5000;
        for (int i = 0; i < total; i++)
        {
            int[] sequence = [i, i + 1, i + 2];
            set.Add(sequence).Should().BeTrue();
        }

        set.Count.Should().Be(total);

        for (int i = 0; i < total; i++)
        {
            int[] sequence = [i, i + 1, i + 2];
            set.Contains(sequence).Should().BeTrue();
            set.Add(sequence).Should().BeFalse();
        }

        set.Count.Should().Be(total);
    }

    [TestMethod]
    public void Add_VariableLengthSequences_GrowArenaCorrectly()
    {
        using SequenceSet<int> set = new(minimumCapacity: 2);

        for (int length = 1; length <= 200; length++)
        {
            int[] sequence = new int[length];
            for (int j = 0; j < length; j++)
            {
                sequence[j] = length * 1000 + j;
            }

            set.Add(sequence).Should().BeTrue();
        }

        set.Count.Should().Be(200);

        for (int length = 1; length <= 200; length++)
        {
            int[] sequence = new int[length];
            for (int j = 0; j < length; j++)
            {
                sequence[j] = length * 1000 + j;
            }

            set.Contains(sequence).Should().BeTrue();
        }
    }

    [TestMethod]
    public void Clear_RemovesAllSequences()
    {
        using SequenceSet<int> set = new();
        set.Add([1, 2]);
        set.Add([3, 4]);

        set.Clear();

        set.Count.Should().Be(0);
        set.Contains([1, 2]).Should().BeFalse();
        set.Add([1, 2]).Should().BeTrue();
        set.Count.Should().Be(1);
    }

    [TestMethod]
    public void Enumerator_YieldsAllSequencesInInsertionOrder()
    {
        using SequenceSet<int> set = new();
        set.Add([1]);
        set.Add([2, 2]);
        set.Add([3, 3, 3]);

        int observed = 0;
        foreach (ReadOnlySpan<int> sequence in set)
        {
            observed++;
            sequence.Length.Should().Be(observed);
            sequence[0].Should().Be(observed);
        }

        observed.Should().Be(3);
    }

    [TestMethod]
    public void Add_CharSequences_InternsCorrectly()
    {
        using SequenceSet<char> set = new();
        set.Add("abc".AsSpan()).Should().BeTrue();
        set.Add("abc".AsSpan()).Should().BeFalse();
        set.Add("abd".AsSpan()).Should().BeTrue();
        set.Contains("abc".AsSpan()).Should().BeTrue();
        set.Count.Should().Be(2);
    }

    [TestMethod]
    public void Add_ByteSequences_InternsCorrectly()
    {
        using SequenceSet<byte> set = new();
        set.Add([1, 2, 3]).Should().BeTrue();
        set.Add([1, 2, 3]).Should().BeFalse();
        set.Add([3, 2, 1]).Should().BeTrue();
        set.Count.Should().Be(2);
    }

    [TestMethod]
    public void Dispose_BeforeFirstAdd_DoesNotThrow()
    {
        SequenceSet<int> set = new();
        Action act = set.Dispose;
        act.Should().NotThrow();
    }

    [TestMethod]
    public void Add_AfterDispose_ThrowsObjectDisposedException()
    {
        SequenceSet<int> set = new();
        set.Add([1, 2]);
        set.Dispose();

        Action act = () => set.Add([3]);
        act.Should().Throw<ObjectDisposedException>();
    }

    [TestMethod]
    public void Clear_BeforeFirstAdd_LeavesSetUsable()
    {
        using SequenceSet<int> set = new();

        set.Clear();

        set.Count.Should().Be(0);
        set.Add([1, 2]).Should().BeTrue();
    }

    [TestMethod]
    public void Clear_AfterDispose_ThrowsObjectDisposedException()
    {
        SequenceSet<int> set = new();
        set.Add([1, 2]);
        set.Dispose();

        Action act = set.Clear;
        act.Should().Throw<ObjectDisposedException>();
    }

    [TestMethod]
    public void Add_GrowthWhileAnotherWriterIsActive_ThrowsAndLeavesLookupsWorking()
    {
        using SequenceSet<int> set = new();
        set.Add([1]);
        int[] sequence = new int[1024];
        set.TestAccessor.Dynamic._writerState = 1;
        try
        {
            Action act = () => set.Add(sequence);
            act.Should().Throw<InvalidOperationException>();
            set.Add([1]).Should().BeFalse();
        }
        finally
        {
            set.TestAccessor.Dynamic._writerState = 0;
        }

        set.Add(sequence).Should().BeTrue();
    }

    [TestMethod]
    public void Dispose_WhileWriterIsActive_WaitsForWriterBeforeReturningBuffers()
    {
        SequenceSet<int> set = new();
        set.Add([1]);
        set.TestAccessor.Dynamic._writerState = 1;

        Task dispose = Task.Run(set.Dispose);
        try
        {
            SpinWait.SpinUntil(() => (bool)set.TestAccessor.Dynamic.Disposed, TimeSpan.FromSeconds(30)).Should().BeTrue();
            dispose.IsCompleted.Should().BeFalse();
            ((int[]?)set.TestAccessor.Dynamic._buckets).Should().NotBeNull();
        }
        finally
        {
            set.TestAccessor.Dynamic._writerState = 0;
        }

        dispose.Wait(TimeSpan.FromSeconds(30)).Should().BeTrue();

        int[]? buckets = set.TestAccessor.Dynamic._buckets;
        buckets.Should().BeNull();
        Action act = () => set.Add([2]);
        act.Should().Throw<ObjectDisposedException>();
    }
}
