package com.basitapk.tools;

import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.text.InputType;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputMethodManager;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.TextView;

public final class BrowserActivity extends ToolActivity {
    private EditText address;
    private TextView status;
    private WebView web;
    private boolean failed;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        createScreen("Tarayıcı");
        LinearLayout bar = new LinearLayout(this);
        content.addView(bar);
        address = new EditText(this);
        address.setSingleLine();
        address.setTextColor(Color.WHITE);
        address.setHintTextColor(0xffafbfd8);
        address.setHint("Web adresi");
        address.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI);
        address.setImeOptions(EditorInfo.IME_ACTION_GO);
        bar.addView(address, new LinearLayout.LayoutParams(0, -2, 1));
        Button go = new Button(this);
        go.setText("Git");
        bar.addView(go);
        go.setOnClickListener(view -> navigate());
        address.setOnEditorActionListener((view, action, event) -> {
            if (action != EditorInfo.IME_ACTION_GO) return false;
            navigate();
            return true;
        });

        status = text("", 12);
        web = new WebView(this);
        web.getSettings().setJavaScriptEnabled(true);
        web.getSettings().setDomStorageEnabled(true);
        web.getSettings().setAllowFileAccess(false);
        web.getSettings().setAllowContentAccess(false);
        if (android.os.Build.VERSION.SDK_INT >= 26) web.getSettings().setSafeBrowsingEnabled(true);
        web.setWebViewClient(new WebViewClient() {
            @Override public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                return !isWeb(request.getUrl());
            }
            @Override public void onPageStarted(WebView view, String url, android.graphics.Bitmap icon) {
                failed = false;
                address.setText(url);
                status.setText("Sayfa yükleniyor…");
            }
            @Override public void onReceivedError(WebView view, WebResourceRequest request, WebResourceError error) {
                if (!request.isForMainFrame()) return;
                failed = true;
                status.setText("Bağlantı kurulamadı. Adresi ve internet bağlantısını kontrol et.");
            }
            @Override public void onReceivedHttpError(WebView view, WebResourceRequest request,
                                                       android.webkit.WebResourceResponse error) {
                if (!request.isForMainFrame()) return;
                failed = true;
                status.setText("Sunucu yanıtı: HTTP " + error.getStatusCode());
            }
            @Override public void onPageFinished(WebView view, String url) {
                if (!failed) status.setText("");
            }
        });
        content.addView(web, new LinearLayout.LayoutParams(-1, 0, 1));
        if (state == null || web.restoreState(state) == null) {
            address.setText("https://example.com");
            navigate();
        }
    }

    private boolean isWeb(Uri uri) {
        return ("https".equalsIgnoreCase(uri.getScheme()) || "http".equalsIgnoreCase(uri.getScheme()))
            && uri.getHost() != null;
    }

    private void navigate() {
        String url = address.getText().toString().trim();
        if (url.isEmpty()) return;
        if (!url.contains("://")) url = "https://" + url;
        if (!isWeb(Uri.parse(url))) {
            status.setText("Geçerli bir web adresi yaz.");
            return;
        }
        ((InputMethodManager)getSystemService(INPUT_METHOD_SERVICE))
            .hideSoftInputFromWindow(address.getWindowToken(), 0);
        address.clearFocus();
        web.loadUrl(url);
    }

    @Override protected void onSaveInstanceState(Bundle state) {
        super.onSaveInstanceState(state);
        web.saveState(state);
    }

    @Override @SuppressWarnings("deprecation") public void onBackPressed() {
        if (web.canGoBack()) web.goBack();
        else super.onBackPressed();
    }

    @Override protected void onDestroy() {
        content.removeView(web);
        web.destroy();
        super.onDestroy();
    }
}
