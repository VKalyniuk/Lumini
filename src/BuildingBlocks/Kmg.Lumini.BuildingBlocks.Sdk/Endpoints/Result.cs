using System.Net;
using System.Text.Json.Serialization;

namespace Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;

public class Result<TResult>
{
    public bool IsSuccess { get; set; }

    public bool IsFailure => !IsSuccess;

    /// <summary>The payload of a success. Absent on the wire when it is the default.</summary>
    /// <remarks>
    /// Omitted rather than written as <c>null</c>: a refusal is written as
    /// <c>Result&lt;object&gt;</c> and read back as the request's own <c>Result&lt;T&gt;</c>,
    /// and for a value type such as the <see cref="Guid"/> a create returns, <c>TResult?</c> is
    /// not nullable - a <c>null</c> there would make the reader throw, and the caller would
    /// see a fault instead of the status the service decided. <c>WhenWritingDefault</c>
    /// rather than <c>WhenWritingNull</c>, which a value-type member does not allow; nothing is
    /// lost, because an absent member reads back as the same default.
    /// </remarks>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public TResult? Data { get; set; }

    public HttpStatusCode StatusCode { get; set; }

    public string? ExceptionMessage { get; set; }

    //For JSON serializer
    public Result()
    {
        IsSuccess = true;
    }

    protected Result(TResult? data)
    {
        IsSuccess = true;
        Data = data;
        StatusCode = HttpStatusCode.OK;
    }

    protected Result(string exceptionMessage, HttpStatusCode statusCode)
    {
        IsSuccess = false;
        ExceptionMessage = exceptionMessage;
        StatusCode = statusCode;
    }

    public static Result<TResult> Success(TResult data) => new(data);

    public static Result<TResult> Success() => new(default(TResult));

    public static Result<TResult> Failure(Exception exception, HttpStatusCode statusCode = HttpStatusCode.InternalServerError) =>
        new(exception.Message, statusCode);

    public static Result<TResult> Failure(string exceptionMessage, HttpStatusCode statusCode = HttpStatusCode.InternalServerError) =>
        new(exceptionMessage, statusCode);
}

public class Result : Result<object>
{
    //For JSON serializer
    public Result()
    {
        IsSuccess = true;
    }
}
