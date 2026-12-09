namespace CommandMiCorp;

public class FilterReach : IEquatable<FilterReach?>
{
    public string[]? ExtentionFilter;

    /// <summary>
    /// taille maximun des fichiers en Mo
    /// </summary>
    public long? MaxLengthFilter;

    /// <summary>
    /// taille minimun des fichiers en Mo
    /// </summary>
    public long? MinLengthFilter;
    public async IAsyncEnumerable<string> Filter(IEnumerable<string> path)
    {
        if (path == null) yield break;
        if(ExtentionFilter != null) path = FilterExtention(path);
        foreach (var fil in FilterLength(path))
        {
            yield return fil;
        }
    }
    public IEnumerable<string> FilterExtention(IEnumerable<string> path)
    {
        if (ExtentionFilter == null)
        {
            return path;
        }
        try
        {
            return path.Where(p => ExtentionFilter.Contains(Path.GetExtension(p)));
        }
        catch(Exception)
        {
            return [];
        }
    }
    public IEnumerable<string> FilterLength(IEnumerable<string> path)
    {
        if (MaxLengthFilter == null && MinLengthFilter  == null)
        {
            return path;
        }
        if (MaxLengthFilter == null && MinLengthFilter  != null)
        {
            return path.Where(d => new FileInfo(d).Length >= MinLengthFilter);
        }
        if (MaxLengthFilter != null && MinLengthFilter  == null)
        {
            return path.Where(p => new FileInfo(p).Length <= MaxLengthFilter);
        }
        return path.Where(d => new FileInfo(d).Length >= MinLengthFilter).
        Where(p => new FileInfo(p).Length <= MaxLengthFilter);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FilterReach);
    }

    public bool Equals(FilterReach? other)
    {
        return other is not null &&
               EqualityComparer<string[]?>.Default.Equals(ExtentionFilter, other.ExtentionFilter) &&
               MaxLengthFilter == other.MaxLengthFilter &&
               MinLengthFilter == other.MinLengthFilter;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(ExtentionFilter, MaxLengthFilter, MinLengthFilter);
    }

    public FilterReach(string[]? extentionFilter)
    {
        ExtentionFilter = extentionFilter;
    }
    public FilterReach((long? maxLengthFilter, long? minLengthFilter) lengthFilter)
    {
        MaxLengthFilter = lengthFilter.maxLengthFilter;
        MinLengthFilter = lengthFilter.minLengthFilter;
    }
    public FilterReach(string[]? extentionFilter, (long? maxLengthFilter, long? minLengthFilter)? lengthFilter)
    {
        MaxLengthFilter = lengthFilter?.maxLengthFilter;
        MinLengthFilter = lengthFilter?.minLengthFilter;
        ExtentionFilter = extentionFilter;
    }

    public static bool operator ==(FilterReach? left, FilterReach? right)
    {
        return EqualityComparer<FilterReach>.Default.Equals(left, right);
    }

    public static bool operator !=(FilterReach? left, FilterReach? right)
    {
        return !(left == right);
    }
    public static FilterReach operator +(FilterReach left, FilterReach right)
    {
        long? l = (right.MinLengthFilter ?? 0) <= (left.MinLengthFilter ?? 0) ? right.MinLengthFilter ?? 0 : left.MinLengthFilter ?? 0;
        long? r = left.MaxLengthFilter == null && right.MaxLengthFilter == null ?null:
            right.MaxLengthFilter >= left.MaxLengthFilter ? right.MaxLengthFilter: left.MaxLengthFilter;
        string[] ex = [.. left.ExtentionFilter??[]];
        ex = [.. right.ExtentionFilter??[]];
        string[]? ext = left.ExtentionFilter == null && right.ExtentionFilter == null ? null : ex;
        return new(ext, (l, r));
    }
}
