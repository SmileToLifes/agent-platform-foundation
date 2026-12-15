namespace AgentPlatform.BuildingBlocks.Api;

public sealed record ApiResponse<T>(int Code, string Message, T? Data, string RequestId)
{
    public static ApiResponse<T> Success(T data, string requestId) =>
        new(0, "success", data, requestId);

    public static ApiResponse<T> Failure(int code, string message, string requestId) =>
        new(code, message, default, requestId);
}

public sealed record ErrorData(string Code, string Message);
