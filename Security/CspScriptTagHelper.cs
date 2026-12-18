using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TimeCapsule.Security;

[HtmlTargetElement("script")]
public sealed class CspScriptTagHelper : TagHelper
{
    [Microsoft.AspNetCore.Mvc.ViewFeatures.ViewContextAttribute]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (output.Attributes.ContainsName("src"))
        {
            return;
        }

        if (output.Attributes.ContainsName("nonce"))
        {
            return;
        }

        var nonce = ViewContext.HttpContext.Items["CspNonce"]?.ToString();
        if (!string.IsNullOrWhiteSpace(nonce))
        {
            output.Attributes.SetAttribute("nonce", nonce);
        }
    }
}
