using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AcceptanceSystem.Web.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
            return new OkObjectResult(ApiResponse<T>.Ok(result.Value));

        return ToErrorResult<T>(result.Error);
    }

    public static IActionResult ToActionResult(this Result result)
    {
        if (result.IsSuccess)
            return new OkObjectResult(ApiResponse<object>.Ok(new { }));

        return ToErrorResult<object>(result.Error);
    }

    private static IActionResult ToErrorResult<T>(Error error)
    {
        var response = ApiResponse<T>.Fail(error.Code, error.Message);

        return error.Code switch
        {
            "User.NotFound" or "Contract.NotFound" or "Task.NotFound"
                or "Stage.NotFound" or "SubTask.NotFound" or "SubTaskTemplate.NotFound"
                or "DocumentType.NotFound"
                or "File.NotFound" or "Notification.NotFound" =>
                new NotFoundObjectResult(response),
            "User.EmailAlreadyExists" or "Contract.NumberAlreadyExists"
                or "SubTaskTemplate.IsDefault" or "DocumentType.InUse"
                or "Contract.HasActiveTasks" or "Stage.HasActiveTasks" =>
                new ConflictObjectResult(response),
            "Auth.InvalidCredentials" or "Auth.InvalidRefreshToken" =>
                new UnauthorizedObjectResult(response),
            "Auth.UserDeactivated" or "Contract.AccessDenied" or "Task.AccessDenied"
                or "SubTask.AccessDenied" or "File.AccessDenied"
                or "User.AccessDenied" or "User.CannotModifySelf"
                or "Stage.AccessDenied" or "Stage.NotFirstForRP"
                or "SubTask.RoleLeadMissing"
                or "Notification.AccessDenied" =>
                new ObjectResult(response) { StatusCode = StatusCodes.Status403Forbidden },
            _ => new UnprocessableEntityObjectResult(response)
        };
    }
}
