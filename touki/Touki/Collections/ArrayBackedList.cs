// Copyright (c) 2025 Jeremy W Kuhne
// SPDX-License-Identifier: MIT
// See LICENSE file in the project root for full license information

using System.Threading;

namespace Touki.Collections;

/// <summary>
///  Base list implementation that uses an array as its backing storage. Does not allow nulls.
/// </summary>
public abstract class ArrayBackedList<T> : ContiguousList<T> where T : notnull
{
    private T[] _items = [];
    private int _count;

    /// <summary>
    ///  Constructs a new instance of the <see cref="ArrayBackedList{T}"/> class with an initial array.
    /// </summary>
    /// <param name="backingArray">
    ///  The initial backing array to use. This array should not be <see langword="null"/> but can be empty.
    /// </param>
    protected ArrayBackedList(T[] backingArray)
    {
        ArgumentNullException.ThrowIfNull(backingArray);
        _items = backingArray;
    }

    /// <inheritdoc/>
    public override int Count => _count;

    /// <summary>
    ///  Returns <see langword="true"/> if the list is empty, otherwise <see langword="false"/>.
    /// </summary>
    public bool Empty => _count == 0;

    /// <inheritdoc/>
    public override void Clear()
    {
        if (_count > 0 && TypeInfo<T>.IsReferenceOrContainsReferences())
        {
            Array.Clear(_items, 0, _count);
        }

        _count = 0;
    }

    /// <inheritdoc/>
    public override int IndexOf(T item) => _count == 0 ? -1 : Array.IndexOf(_items, item, 0, _count);

    /// <inheritdoc/>
    public override void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_count == _items.Length)
        {
            EnsureCapacity(_count + 1);
        }

        _items[_count++] = item;
    }

    /// <inheritdoc/>
    public override void Insert(int index, T item)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _count);
        ArgumentNullException.ThrowIfNull(item);

        if (_count == _items.Length)
        {
            EnsureCapacity(_count + 1);
        }

        if (index < _count)
        {
            Array.Copy(_items, index, _items, index + 1, _count - index);
        }

        _items[index] = item;
        _count++;
    }

    /// <inheritdoc/>
    public override void RemoveAt(int index)
    {
        if ((uint)index >= (uint)_count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        _count--;
        if (index < _count)
        {
            Array.Copy(_items, index + 1, _items, index, _count - index);
        }

        // Clear the last element to avoid potential memory leaks
#pragma warning disable CS8601 // An unused generic array slot must be reset without changing the direct-store hot path.
        _items[_count] = default;
#pragma warning restore CS8601
    }

    /// <inheritdoc/>
    public override int RemoveAll(Predicate<T> match)
    {
        ArgumentNullException.ThrowIfNull(match);

        int freeIndex = 0;   // the first free slot in items array

        // Find the first item which needs to be removed.
        while (freeIndex < _count && !match(_items[freeIndex]))
        {
            freeIndex++;
        }

        if (freeIndex >= _count)
        {
            return 0;
        }

        int current = freeIndex + 1;
        while (current < _count)
        {
            // Find the first item which needs to be kept.
            while (current < _count && match(_items[current]))
            {
                current++;
            }

            if (current < _count)
            {
                // Copy item to the free slot.
                _items[freeIndex++] = _items[current++];
            }
        }

        if (TypeInfo<T>.IsReferenceOrContainsReferences())
        {
            // Clear the elements so that the gc can reclaim the references.
            Array.Clear(_items, freeIndex, _count - freeIndex);
        }

        int result = _count - freeIndex;
        _count = freeIndex;
        return result;
    }

    /// <summary>
    ///  Ensures that the list can hold at least the specified number of elements.
    /// </summary>
    /// <param name="capacity">The minimum capacity to ensure.</param>
    /// <returns>The new capacity of the list.</returns>
    public int EnsureCapacity(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        return capacity <= _items.Length
            ? _items.Length
            : Grow(capacity);
    }

    // Growth and disposal hand off the backing array with atomic swaps so that only the thread that removes an
    // array from the field returns it. Concurrent misuse can then fail, but cannot return an array twice. The
    // per-item paths are unaffected.
    private int Grow(int capacity)
    {
        ObjectDisposedException.ThrowIf(Disposed, this);

        T[] current = _items;
        if (current.Length > 0 && Enumerating)
        {
            InvalidOperationException.Throw("Cannot return array while enumerating.");
        }

        int newCapacity = checked(current.Length * 2);
        if (newCapacity < capacity)
        {
            newCapacity = capacity;
        }

        T[] newArray = GetNewArray(newCapacity);

        if (_count > 0)
        {
            Array.Copy(current, 0, newArray, 0, _count);
        }

        if (Interlocked.CompareExchange(ref _items, newArray, current) != current)
        {
            ReturnArray(newArray);
            InvalidOperationException.Throw("The list was modified or disposed concurrently.");
        }

        if (current.Length > 0)
        {
            ReturnArray(current);
        }

        // A Dispose that raced the swap may have missed the new array; reclaim it if so.
        if (Disposed)
        {
            ReleaseItems();
            ObjectDisposedException.ThrowIf(condition: true, this);
        }

        return newArray.Length;
    }

    private void ReleaseItems()
    {
        T[] items = Interlocked.Exchange(ref _items, []);
        if (items.Length > 0)
        {
            ReturnArray(items);
        }
    }

    /// <inheritdoc/>
    public override T this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);
            return _items[index];
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);
            _items[index] = value;
        }
    }

    /// <summary>
    ///  Override to provide the logic for obtaining the needed backing array.
    /// </summary>
    /// <param name="minimumCapacity">The array needs to be at leas this size.</param>
    /// <returns>A backing array with at least <paramref name="minimumCapacity"/> elements.</returns>
    protected abstract T[] GetNewArray(int minimumCapacity);


    /// <summary>
    ///  Override to provide the logic for dealing with an array that is no longer needed
    /// </summary>
    /// <param name="array">The array to return. May be empty.</param>
    protected abstract void ReturnArray(T[] array);

    /// <summary>
    ///  Copies all elements of the list to the specified array.
    /// </summary>
    /// <param name="array">The array to copy to.</param>
    public void CopyTo(T[] array) => CopyTo(array, 0);

    /// <inheritdoc/>
    public override void CopyTo(T[] array, int arrayIndex)
    {
        // Delegate error checking to Array.Copy.
        Array.Copy(_items, 0, array, arrayIndex, _count);
    }

    /// <inheritdoc/>
    public override void CopyTo(Array array, int index)
    {
        if ((array is not null) && (array.Rank != 1))
        {
            ArgumentException.Throw(nameof(array), "Multidimensional arrays are not supported.");
        }

        // Delegate other error checking to Array.Copy.
#pragma warning disable CS8604 // Preserve Array.Copy's null validation and exception behavior.
        Array.Copy(_items, 0, array, index, _count);
#pragma warning restore CS8604
    }

    /// <summary>
    ///  Copies a range of elements from the list to the specified array.
    /// </summary>
    /// <param name="index">The index in the list at which copying begins.</param>
    /// <param name="array">The array to copy to.</param>
    /// <param name="arrayIndex">The index in the array at which copying begins.</param>
    /// <param name="count">The number of elements to copy.</param>
    /// <exception cref="ArgumentException">The source range extends beyond the end of the list.</exception>
    public void CopyTo(int index, T[] array, int arrayIndex, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (count > _count - index)
        {
            throw new ArgumentException("The source range extends beyond the end of the list.");
        }

        Array.Copy(_items, index, array, arrayIndex, count);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (Enumerating)
            {
                InvalidOperationException.Throw("Cannot return array while enumerating.");
            }

            _count = 0;
            ReleaseItems();
        }
    }

    /// <inheritdoc/>
    public override Span<T> UnsafeValues => new(_items, 0, _count);

    /// <inheritdoc/>
    public override ReadOnlySpan<T> Values => new(_items, 0, _count);
}
