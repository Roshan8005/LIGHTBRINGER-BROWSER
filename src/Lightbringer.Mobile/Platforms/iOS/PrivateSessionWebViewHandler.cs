using CoreGraphics;
using Microsoft.Maui.Handlers;
using WebKit;

namespace Lightbringer.Mobile;

public sealed class PrivateSessionWebViewHandler : WebViewHandler
{
    protected override WKWebView CreatePlatformView()
    {
        var configuration = new WKWebViewConfiguration
        {
            WebsiteDataStore = WKWebsiteDataStore.NonPersistentDataStore
        };

        // No WKScriptMessageHandler or other JavaScript-to-native bridge is registered.
        return new WKWebView(CGRect.Empty, configuration);
    }
}
