using System.Text;
using CarbonIT.Helpdesk.Application.Indexing;

namespace CarbonIT.Helpdesk.Infrastructure.Indexing;

public sealed class FileSourceCatalog : ISourceCatalog
{
    private readonly string _registryPath;

    public FileSourceCatalog(string registryPath)
    {
        _registryPath = registryPath;
    }

    public IReadOnlyList<RegistryEntry> Read()
    {
        if (!File.Exists(_registryPath))
        {
            throw new FileNotFoundException("Kaynak kaydı bulunamadı.", _registryPath);
        }

        return SourceRegistryParser.Parse(File.ReadAllText(_registryPath));
    }
}

public sealed class SourcePathResolver
{
    private readonly string _root;

    public SourcePathResolver(string root)
    {
        _root = Path.GetFullPath(root);
    }

    public string Resolve(string place)
    {
        var relative = place.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var direct = Find(Path.Combine(_root, relative));
        if (direct is not null)
        {
            return direct;
        }

        var docsPrefix = "docs" + Path.DirectorySeparatorChar;
        if (relative.StartsWith(docsPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var stripped = Find(Path.Combine(_root, relative[docsPrefix.Length..]));
            if (stripped is not null)
            {
                return stripped;
            }
        }

        throw new FileNotFoundException("Kayıtlı dosya bulunamadı.", place);
    }

    private string? Find(string path)
    {
        var full = Path.GetFullPath(path);
        EnsureInside(full);
        if (File.Exists(full))
        {
            return full;
        }

        var directory = Path.GetDirectoryName(full);
        var fileName = Path.GetFileName(full);
        if (directory is null || !Directory.Exists(directory))
        {
            return null;
        }

        var wanted = fileName.Normalize(NormalizationForm.FormC);
        foreach (var candidate in Directory.EnumerateFiles(directory))
        {
            EnsureInside(candidate);
            if (Path.GetFileName(candidate).Normalize(NormalizationForm.FormC) == wanted)
            {
                return candidate;
            }
        }

        return null;
    }

    private void EnsureInside(string fullPath)
    {
        var root = _root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var candidate = Path.GetFullPath(fullPath);
        if (!candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(candidate.TrimEnd(Path.DirectorySeparatorChar), _root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Kaynak kökün dışında.");
        }
    }
}
