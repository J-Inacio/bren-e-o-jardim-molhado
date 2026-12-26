using System;

public sealed class ItemInventory<T> where T : class
{
    public const int DefaultCapacity = 3;

    readonly T[] items;
    int head;
    int count;

    public ItemInventory(int capacity = DefaultCapacity) { items = new T[capacity]; }

    public int Capacity => items.Length;
    public int Count => count;
    public event Action Changed;

    public T Get(int i) => i >= 0 && i < count ? items[(head + i) % items.Length] : null;

    public bool TryAdd(T item)
    {
        if (item == null || count >= items.Length) return false;
        items[(head + count) % items.Length] = item;
        count++;
        Changed?.Invoke();
        return true;
    }

    public T Peek() => Get(0);

    public T TryUse()
    {
        if (count == 0) return null;
        T item = items[head];
        items[head] = null;
        head = (head + 1) % items.Length;
        count--;
        Changed?.Invoke();
        return item;
    }

    public void Clear()
    {
        if (count == 0) return;
        Array.Clear(items, 0, items.Length);
        head = 0;
        count = 0;
        Changed?.Invoke();
    }
}
