using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TimeCapsule.Security;

/// <summary>
/// Agrega el nonce de la solicitud a scripts Razor en línea para que cumplan la política CSP.
/// No modifica scripts externos ni elementos que ya declaren un nonce.
/// </summary>
[HtmlTargetElement("script")]
public sealed class CspScriptTagHelper : TagHelper
{
    [Microsoft.AspNetCore.Mvc.ViewFeatures.ViewContextAttribute]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>
    /// Incorpora al elemento el nonce generado en el middleware, si corresponde.
    /// </summary>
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
