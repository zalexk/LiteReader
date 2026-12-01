using System;
using System.Collections.Generic;
using System.Drawing;

namespace LiteReader.Pdf
{
    /// <summary>瓦片缓存键：页号 + 缩放桶（zoom*1000）+ 列 + 行。</summary>
    internal struct TileKey : IEquatable<TileKey>
    {
        public int Page;
        public int Bucket;
        public int Col;
        public int Row;

        public TileKey(int page, int bucket, int col, int row)
        {
            Page = page;
            Bucket = bucket;
            Col = col;
            Row = row;
        }

        public bool Equals(TileKey other)
        {
            return Page == other.Page && Bucket == other.Bucket && Col == other.Col && Row == other.Row;
        }

        public override bool Equals(object obj)
        {
            return obj is TileKey && Equals((TileKey)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Page * 397;
                h = h * 397 + Bucket;
                h = h * 397 + Col;
                h = h * 397 + Row;
                return h;
            }
        }

        public override string ToString()
        {
            return string.Format("{0}/{1}/{2},{3}", Page, Bucket, Col, Row);
        }
    }

    /// <summary>LRU 位图缓存，按字节预算驱逐。</summary>
    internal sealed class TileCache : IDisposable
    {
        private sealed class Entry
        {
            public TileKey Key;
            public Bitmap Bitmap;
            public long Bytes;
        }

        private readonly Dictionary<TileKey, LinkedListNode<Entry>> _map = new Dictionary<TileKey, LinkedListNode<Entry>>();
        private readonly LinkedList<Entry> _lru = new LinkedList<Entry>();
        private long _budget;
        private long _used;

        public TileCache(long budgetBytes)
        {
            _budget = budgetBytes;
        }

        public long BudgetBytes
        {
            get { return _budget; }
            set
            {
                _budget = Math.Max(16L * 1024 * 1024, value);
                Evict();
            }
        }

        public long UsedBytes { get { return _used; } }
        public int Count { get { return _map.Count; } }

        public bool TryGet(TileKey key, out Bitmap bitmap)
        {
            LinkedListNode<Entry> node;
            if (_map.TryGetValue(key, out node))
            {
                _lru.Remove(node);
                _lru.AddFirst(node);
                bitmap = node.Value.Bitmap;
                return true;
            }
            bitmap = null;
            return false;
        }

        public void Put(TileKey key, Bitmap bitmap)
        {
            if (bitmap == null) return;
            LinkedListNode<Entry> existing;
            if (_map.TryGetValue(key, out existing))
            {
                _lru.Remove(existing);
                _map.Remove(key);
                DestroyEntry(existing.Value);
            }
            Entry e = new Entry();
            e.Key = key;
            e.Bitmap = bitmap;
            e.Bytes = (long)bitmap.Width * bitmap.Height * 4;
            _used += e.Bytes;
            LinkedListNode<Entry> node = _lru.AddFirst(e);
            _map[key] = node;
            Evict();
        }

        private void Evict()
        {
            while (_used > _budget && _lru.Count > 1)
            {
                LinkedListNode<Entry> last = _lru.Last;
                _lru.RemoveLast();
                _map.Remove(last.Value.Key);
                DestroyEntry(last.Value);
            }
        }

        private void DestroyEntry(Entry e)
        {
            _used -= e.Bytes;
            if (e.Bitmap != null)
            {
                try { e.Bitmap.Dispose(); }
                catch (Exception) { }
                e.Bitmap = null;
            }
        }

        public void Clear()
        {
            foreach (Entry e in _lru)
            {
                DestroyEntry(e);
            }
            _lru.Clear();
            _map.Clear();
            _used = 0;
        }

        public void Dispose()
        {
            Clear();
        }
    }
}
