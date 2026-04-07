namespace Bdaya.Abp.MongoDBMigrator.Design;

using System.Text;

public class IndentedStringBuilder
{
    private const string IndentString = "    ";
    private readonly StringBuilder _sb = new();
    private int _indent;
    private bool _indentPending = true;

    public IndentedStringBuilder Append(string value)
    {
        DoIndent();
        _sb.Append(value);
        return this;
    }

    public IndentedStringBuilder AppendLine()
    {
        _sb.AppendLine();
        _indentPending = true;
        return this;
    }

    public IndentedStringBuilder AppendLine(string value)
    {
        DoIndent();
        _sb.AppendLine(value);
        _indentPending = true;
        return this;
    }

    public IndentedStringBuilder AppendLines(string value)
    {
        foreach (var line in value.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.Length > 0)
                AppendLine(trimmed);
            else
                AppendLine();
        }
        return this;
    }

    public IDisposable Indent()
    {
        _indent++;
        return new IndentDisposable(this);
    }

    public IndentedStringBuilder DecrementIndent()
    {
        if (_indent > 0) _indent--;
        return this;
    }

    public override string ToString() => _sb.ToString();

    private void DoIndent()
    {
        if (_indentPending)
        {
            for (var i = 0; i < _indent; i++)
                _sb.Append(IndentString);
            _indentPending = false;
        }
    }

    private sealed class IndentDisposable(IndentedStringBuilder builder) : IDisposable
    {
        public void Dispose() => builder.DecrementIndent();
    }
}
