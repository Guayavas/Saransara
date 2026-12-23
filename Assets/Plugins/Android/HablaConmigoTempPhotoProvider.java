package com.hablaconmigo.nativebridge;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;

/**
 * Minimal ContentProvider (no AndroidX dependency) that grants temporary URI access
 * exclusively to the single camera capture file inside app cache.
 */
public class HablaConmigoTempPhotoProvider extends ContentProvider {
    private static final String CAPTURE_FILE_NAME = "hc_camera_capture.jpg";
    private static final String CAPTURE_PATH = "/capture.jpg";

    public static File getCaptureFile(Context context) {
        return new File(context.getCacheDir(), CAPTURE_FILE_NAME);
    }

    public static Uri getCaptureUri(Context context) {
        String authority = context.getPackageName() + ".hcmediaprovider";
        return new Uri.Builder()
                .scheme("content")
                .authority(authority)
                .path(CAPTURE_PATH)
                .build();
    }

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public String getType(Uri uri) {
        return isCaptureUri(uri) ? "image/jpeg" : null;
    }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!isCaptureUri(uri) || getContext() == null) {
            throw new FileNotFoundException("Unsupported URI: " + uri);
        }

        File file = getCaptureFile(getContext());
        File parent = file.getParentFile();
        if (parent != null && !parent.exists()) {
            parent.mkdirs();
        }
        int parsedMode = ParcelFileDescriptor.parseMode(mode != null ? mode : "r");
        return ParcelFileDescriptor.open(file, parsedMode);
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection, String[] selectionArgs, String sortOrder) {
        if (!isCaptureUri(uri) || getContext() == null) {
            return null;
        }

        File file = getCaptureFile(getContext());
        String[] cols = (projection != null && projection.length > 0)
                ? projection
                : new String[]{OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};

        MatrixCursor cursor = new MatrixCursor(cols, 1);
        MatrixCursor.RowBuilder row = cursor.newRow();
        for (String col : cols) {
            if (OpenableColumns.DISPLAY_NAME.equals(col)) {
                row.add(CAPTURE_FILE_NAME);
            } else if (OpenableColumns.SIZE.equals(col)) {
                row.add(file.exists() ? file.length() : 0L);
            } else {
                row.add(null);
            }
        }
        return cursor;
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        return null;
    }

    @Override
    public int delete(Uri uri, String selection, String[] selectionArgs) {
        return 0;
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) {
        return 0;
    }

    private static boolean isCaptureUri(Uri uri) {
        return uri != null && CAPTURE_PATH.equals(uri.getPath());
    }
}
