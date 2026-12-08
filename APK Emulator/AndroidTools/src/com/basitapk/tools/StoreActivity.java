package com.basitapk.tools;

import android.content.ActivityNotFoundException;
import android.content.ClipData;
import android.content.Intent;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.DocumentsContract;
import android.provider.Settings;
import android.widget.Button;
import android.widget.TextView;
import java.util.ArrayList;

public final class StoreActivity extends ToolActivity {
    private static final int PICK = 1, ALLOW = 2, INSTALL = 3;
    private static final String APK = "application/vnd.android.package-archive";
    private final ArrayList<Uri> queue = new ArrayList<>();
    private TextView status;
    private Button pick;
    private int installed;
    private int skipped;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        createScreen("APK Kitaplığı");
        text("Android'deki APK dosyalarını seç. Her uygulama Android'in kurulum ekranında onaylanır.", 15);
        pick = button("APK dosyalarını seç", view -> {
            Intent files = new Intent(Intent.ACTION_OPEN_DOCUMENT)
                .setType(APK).addCategory(Intent.CATEGORY_OPENABLE)
                .putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true)
                .putExtra(DocumentsContract.EXTRA_INITIAL_URI, DocumentsContract.buildDocumentUri(
                    "com.android.externalstorage.documents", "primary:Download"));
            startActivityForResult(files, PICK);
        });
        status = text("Bilgisayardaki dosyaları Windows yan panelinden ekleyebilirsin.", 14);
        if (state != null) {
            ArrayList<Uri> saved = state.getParcelableArrayList("queue");
            if (saved != null) queue.addAll(saved);
            installed = state.getInt("installed");
            skipped = state.getInt("skipped");
            pick.setEnabled(queue.isEmpty());
        }
    }

    @Override protected void onSaveInstanceState(Bundle state) {
        super.onSaveInstanceState(state);
        state.putParcelableArrayList("queue", queue);
        state.putInt("installed", installed);
        state.putInt("skipped", skipped);
    }

    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request == PICK && result == RESULT_OK && data != null) {
            queue.clear();
            ClipData files = data.getClipData();
            if (files != null) {
                for (int index = 0; index < files.getItemCount(); index++)
                    queue.add(files.getItemAt(index).getUri());
            } else if (data.getData() != null) {
                queue.add(data.getData());
            }
            if (queue.isEmpty()) return;
            installed = skipped = 0;
            pick.setEnabled(false);
            if (canInstall()) installNext();
            else startActivityForResult(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                Uri.parse("package:" + getPackageName())), ALLOW);
        } else if (request == ALLOW) {
            if (canInstall()) installNext();
            else {
                queue.clear();
                pick.setEnabled(true);
                status.setText("Kurulum izni verilmedi. Dilersen dosyaları tekrar seçebilirsin.");
            }
        } else if (request == INSTALL && !queue.isEmpty()) {
            queue.remove(0);
            if (result == RESULT_OK) installed++;
            else skipped++;
            installNext();
        }
    }

    private boolean canInstall() {
        return Build.VERSION.SDK_INT < 26 || getPackageManager().canRequestPackageInstalls();
    }

    private void installNext() {
        while (!queue.isEmpty()) {
            status.setText("Kurulum sırasında " + queue.size() + " APK kaldı.");
            try {
                Intent install = new Intent(Intent.ACTION_INSTALL_PACKAGE, queue.get(0))
                    .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
                    .putExtra(Intent.EXTRA_RETURN_RESULT, true);
                startActivityForResult(install, INSTALL);
                return;
            } catch (ActivityNotFoundException | SecurityException denied) {
                queue.remove(0);
                skipped++;
            }
        }
        pick.setEnabled(true);
        status.setText(installed + " yüklendi · " + skipped + " atlandı. Yüklü uygulamaları ana ekrandan açabilirsin.");
    }
}
