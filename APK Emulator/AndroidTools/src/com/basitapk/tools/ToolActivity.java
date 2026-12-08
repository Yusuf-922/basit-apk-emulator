package com.basitapk.tools;

import android.app.Activity;
import android.graphics.Color;
import android.os.Bundle;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;

abstract class ToolActivity extends Activity {
    LinearLayout content;

    void createScreen(String title) {
        getWindow().setStatusBarColor(0xff141b2b);
        getWindow().setNavigationBarColor(0xff141b2b);
        content = new LinearLayout(this);
        content.setOrientation(LinearLayout.VERTICAL);
        content.setPadding(dp(16), dp(12), dp(16), dp(12));
        content.setBackgroundColor(0xff141b2b);
        setContentView(content);
        text(title, 24);
    }

    int dp(int size) {
        return Math.round(size * getResources().getDisplayMetrics().density);
    }

    TextView text(String value, int size) {
        TextView label = new TextView(this);
        label.setText(value);
        label.setTextSize(size);
        label.setTextColor(Color.WHITE);
        label.setPadding(0, dp(8), 0, dp(8));
        content.addView(label);
        return label;
    }

    Button button(String label, View.OnClickListener click) {
        Button button = new Button(this);
        button.setText(label);
        button.setAllCaps(false);
        button.setOnClickListener(click);
        content.addView(button);
        return button;
    }
}
