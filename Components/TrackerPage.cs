namespace ExpenseTrackerServerApp.Components;

public class TrackerPage : Microsoft.AspNetCore.Components.ComponentBase
{
    [Microsoft.AspNetCore.Components.CascadingParameter]
    private Task<Microsoft.AspNetCore.Components.Authorization.AuthenticationState> State { get; set; } = default!;
    protected bool Can(string permission) => State.IsCompletedSuccessfully &&
        Services.Access.Can(State.Result.User, permission);

    protected bool Busy;
    protected string? Error, Message;

    protected async Task Run(Func<Task> action, string? success = null)
    {
        Busy = true;
        Error = Message = null;
        try
        {
            await action();
            Message = success;
        }
        catch (ArgumentException ex) { Error = ex.Message; }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Tracker operation failed");
            Error = "Unable to complete this request. Refresh and try again.";
        }
        finally { Busy = false; }
    }

    [Microsoft.AspNetCore.Components.Inject]
    private ILogger<TrackerPage> Logger { get; set; } = default!;
}

