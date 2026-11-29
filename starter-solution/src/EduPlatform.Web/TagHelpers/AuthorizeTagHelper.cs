using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace EduPlatform.Web.TagHelpers;

/// <summary>
/// Removes an element (and everything inside it) from the output unless the current user
/// is in one of <c>asp-roles</c> (comma-separated) or satisfies <c>asp-policy</c> (Ch.21 §21.6).
/// Server-side: the markup never reaches the browser.
/// <example><c>&lt;a asp-controller="Instructor" asp-action="Index" asp-roles="Instructor"&gt;Instructor&lt;/a&gt;</c></example>
/// </summary>
[HtmlTargetElement("*", Attributes = "asp-policy")]
[HtmlTargetElement("*", Attributes = "asp-roles")]
public class AuthorizeTagHelper : TagHelper
{
    private readonly IAuthorizationService _auth;

    public AuthorizeTagHelper(IAuthorizationService auth) => _auth = auth;

    [HtmlAttributeName("asp-policy")]
    public string? Policy { get; set; }

    [HtmlAttributeName("asp-roles")]
    public string? Roles { get; set; }

    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    // Run before other tag helpers (e.g. the anchor helper) so suppressed elements skip their work.
    public override int Order => -1000;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var user = ViewContext.HttpContext.User;

        if (!string.IsNullOrWhiteSpace(Roles))
        {
            var allowed = Roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                               .Any(user.IsInRole);
            if (!allowed)
            {
                output.SuppressOutput();
                return;
            }
        }

        if (!string.IsNullOrWhiteSpace(Policy))
        {
            var result = await _auth.AuthorizeAsync(user, Policy);
            if (!result.Succeeded) output.SuppressOutput();
        }
    }
}
