using Microsoft.JSInterop;

namespace HealthcareMarketing.Web.Services;

public sealed class JsBridge(IJSRuntime jsRuntime)
{
    private IJSObjectReference? _module;

    private async ValueTask<IJSObjectReference> ModuleAsync() =>
        _module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/site.js");

    public async Task InitPageAsync()
    {
        var module = await ModuleAsync();
        await module.InvokeVoidAsync("initPage");
    }
}
