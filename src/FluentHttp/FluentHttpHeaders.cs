using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using System.Text;

namespace Fuzn.FluentHttp;

/// <summary>
/// A read-only view of all headers received in an HTTP response. Combines the headers that .NET splits
/// between <see cref="HttpResponseMessage.Headers"/> and <see cref="HttpContent.Headers"/>
/// (e.g., Content-Type and Expires). Header names are case-insensitive.
/// </summary>
public sealed class FluentHttpHeaders : IEnumerable<KeyValuePair<string, IEnumerable<string>>>
{
    private readonly HttpResponseMessage _response;

    internal FluentHttpHeaders(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        _response = response;
    }

    /// <summary>
    /// Gets all values of the specified header.
    /// </summary>
    /// <param name="name">The header name (case-insensitive).</param>
    /// <returns>The header values.</returns>
    /// <exception cref="KeyNotFoundException">Thrown when the header is not present.</exception>
    public string[] this[string name] => TryGetValues(name, out var values)
        ? values.ToArray()
        : throw new KeyNotFoundException($"The response does not contain the header '{name}'.");

    /// <summary>
    /// Gets all values of the specified header.
    /// </summary>
    /// <param name="name">The header name (case-insensitive).</param>
    /// <returns>The header values.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the header is not present.</exception>
    public IEnumerable<string> GetValues(string name) => TryGetValues(name, out var values)
        ? values
        : throw new InvalidOperationException($"The response does not contain the header '{name}'.");

    /// <summary>
    /// Attempts to get all values of the specified header.
    /// </summary>
    /// <param name="name">The header name (case-insensitive).</param>
    /// <param name="values">When this method returns, contains the header values if the header is present; otherwise, <c>null</c>.</param>
    /// <returns><c>true</c> if the header is present; otherwise, <c>false</c>.</returns>
    public bool TryGetValues(string name, [NotNullWhen(true)] out IEnumerable<string>? values)
    {
        ArgumentNullException.ThrowIfNull(name);

        var inResponse = _response.Headers.TryGetValues(name, out var responseValues);
        var inContent = _response.Content.Headers.TryGetValues(name, out var contentValues);

        // A custom header can be in both collections when the response was built by hand.
        values = inResponse && inContent
            ? responseValues!.Concat(contentValues!).ToArray()
            : responseValues ?? contentValues;

        return inResponse || inContent;
    }

    /// <summary>
    /// Determines whether the specified header is present.
    /// </summary>
    /// <param name="name">The header name (case-insensitive).</param>
    /// <returns><c>true</c> if the header is present; otherwise, <c>false</c>.</returns>
    public bool Contains(string name) => TryGetValues(name, out _);

    /// <summary>
    /// Returns an enumerator that iterates through all headers. Each header name occurs once.
    /// </summary>
    /// <returns>An enumerator of header names and their values.</returns>
    public IEnumerator<KeyValuePair<string, IEnumerable<string>>> GetEnumerator()
    {
        foreach (var header in _response.Headers)
        {
            yield return _response.Content.Headers.TryGetValues(header.Key, out var contentValues)
                ? new(header.Key, header.Value.Concat(contentValues).ToArray())
                : header;
        }

        foreach (var header in _response.Content.Headers)
        {
            if (!_response.Headers.TryGetValues(header.Key, out _))
                yield return header;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Returns all headers as text, with one header per line.
    /// </summary>
    /// <returns>A string containing all headers.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder();
        foreach (var header in this)
            sb.AppendLine($"{header.Key}: {string.Join(", ", header.Value)}");

        return sb.ToString();
    }

    /// <summary>
    /// Gets the parsed values of the Accept-Ranges header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<string> AcceptRanges => _response.Headers.AcceptRanges;

    /// <summary>
    /// Gets the parsed value of the Age header, or <c>null</c> if not specified.
    /// </summary>
    public TimeSpan? Age => _response.Headers.Age;

    /// <summary>
    /// Gets the parsed value of the Cache-Control header, or <c>null</c> if not specified.
    /// </summary>
    public CacheControlHeaderValue? CacheControl => _response.Headers.CacheControl;

    /// <summary>
    /// Gets the parsed values of the Connection header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<string> Connection => _response.Headers.Connection;

    /// <summary>
    /// Gets a value indicating whether the Connection header contains "close", or <c>null</c> if not specified.
    /// </summary>
    public bool? ConnectionClose => _response.Headers.ConnectionClose;

    /// <summary>
    /// Gets the parsed value of the Date header, or <c>null</c> if not specified.
    /// </summary>
    public DateTimeOffset? Date => _response.Headers.Date;

    /// <summary>
    /// Gets the parsed value of the ETag header, or <c>null</c> if not specified.
    /// </summary>
    public EntityTagHeaderValue? ETag => _response.Headers.ETag;

    /// <summary>
    /// Gets the parsed value of the Location header, or <c>null</c> if not specified.
    /// </summary>
    public Uri? Location => _response.Headers.Location;

    /// <summary>
    /// Gets the parsed values of the Pragma header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<NameValueHeaderValue> Pragma => _response.Headers.Pragma;

    /// <summary>
    /// Gets the parsed values of the Proxy-Authenticate header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<AuthenticationHeaderValue> ProxyAuthenticate => _response.Headers.ProxyAuthenticate;

    /// <summary>
    /// Gets the parsed value of the Retry-After header, or <c>null</c> if not specified.
    /// </summary>
    public RetryConditionHeaderValue? RetryAfter => _response.Headers.RetryAfter;

    /// <summary>
    /// Gets the parsed values of the Server header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<ProductInfoHeaderValue> Server => _response.Headers.Server;

    /// <summary>
    /// Gets the parsed values of the Trailer header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<string> Trailer => _response.Headers.Trailer;

    /// <summary>
    /// Gets the parsed values of the Transfer-Encoding header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<TransferCodingHeaderValue> TransferEncoding => _response.Headers.TransferEncoding;

    /// <summary>
    /// Gets a value indicating whether the Transfer-Encoding header contains "chunked", or <c>null</c> if not specified.
    /// </summary>
    public bool? TransferEncodingChunked => _response.Headers.TransferEncodingChunked;

    /// <summary>
    /// Gets the parsed values of the Upgrade header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<ProductHeaderValue> Upgrade => _response.Headers.Upgrade;

    /// <summary>
    /// Gets the parsed values of the Vary header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<string> Vary => _response.Headers.Vary;

    /// <summary>
    /// Gets the parsed values of the Via header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<ViaHeaderValue> Via => _response.Headers.Via;

    /// <summary>
    /// Gets the parsed values of the Warning header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<WarningHeaderValue> Warning => _response.Headers.Warning;

    /// <summary>
    /// Gets the parsed values of the WWW-Authenticate header. Empty if not specified.
    /// </summary>
    public HttpHeaderValueCollection<AuthenticationHeaderValue> WwwAuthenticate => _response.Headers.WwwAuthenticate;

    /// <summary>
    /// Gets the parsed values of the Allow header. Empty if not specified.
    /// </summary>
    public ICollection<string> Allow => _response.Content.Headers.Allow;

    /// <summary>
    /// Gets the parsed value of the Content-Disposition header, or <c>null</c> if not specified.
    /// </summary>
    public ContentDispositionHeaderValue? ContentDisposition => _response.Content.Headers.ContentDisposition;

    /// <summary>
    /// Gets the parsed values of the Content-Encoding header. Empty if not specified.
    /// </summary>
    public ICollection<string> ContentEncoding => _response.Content.Headers.ContentEncoding;

    /// <summary>
    /// Gets the parsed values of the Content-Language header. Empty if not specified.
    /// </summary>
    public ICollection<string> ContentLanguage => _response.Content.Headers.ContentLanguage;

    /// <summary>
    /// Gets the parsed value of the Content-Length header, or <c>null</c> if not specified.
    /// </summary>
    public long? ContentLength => _response.Content.Headers.ContentLength;

    /// <summary>
    /// Gets the parsed value of the Content-Location header, or <c>null</c> if not specified.
    /// </summary>
    public Uri? ContentLocation => _response.Content.Headers.ContentLocation;

    /// <summary>
    /// Gets the parsed value of the Content-MD5 header, or <c>null</c> if not specified.
    /// </summary>
    public byte[]? ContentMD5 => _response.Content.Headers.ContentMD5;

    /// <summary>
    /// Gets the parsed value of the Content-Range header, or <c>null</c> if not specified.
    /// </summary>
    public ContentRangeHeaderValue? ContentRange => _response.Content.Headers.ContentRange;

    /// <summary>
    /// Gets the parsed value of the Content-Type header, or <c>null</c> if not specified.
    /// </summary>
    public MediaTypeHeaderValue? ContentType => _response.Content.Headers.ContentType;

    /// <summary>
    /// Gets the parsed value of the Expires header, or <c>null</c> if not specified.
    /// A value that is not a date, such as the common <c>Expires: 0</c>, gives <see cref="DateTimeOffset.MinValue"/>;
    /// use <see cref="GetValues"/> to read the value as it was sent.
    /// </summary>
    public DateTimeOffset? Expires => _response.Content.Headers.Expires;

    /// <summary>
    /// Gets the parsed value of the Last-Modified header, or <c>null</c> if not specified.
    /// </summary>
    public DateTimeOffset? LastModified => _response.Content.Headers.LastModified;
}
