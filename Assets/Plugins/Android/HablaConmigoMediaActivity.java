package com.hablaconmigo.nativebridge;

import android.app.Activity;
import android.content.ClipData;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.MediaStore;

import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;

/**
 * Translucent helper Activity that invokes the Android system Gallery or Camera intent,
 * reads EXIF orientation, normalizes + resizes the bitmap to an upright PNG in app cache,
 * and returns the temp file path to Unity C#.
 */
public class HablaConmigoMediaActivity extends Activity {
    public interface Callback {
        void onResult(String filePath, String errorCode);
    }

    private static final String EXTRA_MODE = "mode";
    private static final String EXTRA_MAX_DIM = "maxDimension";
    private static final String MODE_GALLERY = "gallery";
    private static final String MODE_CAMERA = "camera";

    private static final int REQ_GALLERY = 4101;
    private static final int REQ_CAMERA = 4102;

    private static Callback sCallback;
    private static int sMaxDimension = 512;

    private String mode = MODE_GALLERY;
    private boolean launched = false;

    public static void openGallery(Activity unityActivity, int maxDimension, Callback callback) {
        launch(unityActivity, MODE_GALLERY, maxDimension, callback);
    }

    public static void openCamera(Activity unityActivity, int maxDimension, Callback callback) {
        launch(unityActivity, MODE_CAMERA, maxDimension, callback);
    }

    private static void launch(Activity unityActivity, String mode, int maxDimension, Callback callback) {
        if (unityActivity == null) {
            if (callback != null) callback.onResult("", "NO_ACTIVITY");
            return;
        }

        sCallback = callback;
        sMaxDimension = Math.max(64, maxDimension);

        Intent intent = new Intent(unityActivity, HablaConmigoMediaActivity.class);
        intent.putExtra(EXTRA_MODE, mode);
        intent.putExtra(EXTRA_MAX_DIM, sMaxDimension);
        unityActivity.startActivity(intent);
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        Intent incoming = getIntent();
        if (incoming != null) {
            String m = incoming.getStringExtra(EXTRA_MODE);
            if (m != null && m.length() > 0) mode = m;
            sMaxDimension = Math.max(64, incoming.getIntExtra(EXTRA_MAX_DIM, sMaxDimension));
        }

        if (savedInstanceState != null) {
            launched = savedInstanceState.getBoolean("launched", false);
            return;
        }

        if (!launched) {
            launched = true;
            if (MODE_CAMERA.equals(mode)) {
                launchCameraIntent();
            } else {
                launchGalleryIntent();
            }
        }
    }

    @Override
    protected void onSaveInstanceState(Bundle outState) {
        super.onSaveInstanceState(outState);
        outState.putBoolean("launched", launched);
    }

    private void launchGalleryIntent() {
        Intent intent = null;

        if (Build.VERSION.SDK_INT >= 33) {
            Intent pickImages = new Intent("android.provider.action.PICK_IMAGES");
            if (pickImages.resolveActivity(getPackageManager()) != null) {
                intent = pickImages;
            }
        }

        if (intent == null) {
            intent = new Intent(Intent.ACTION_GET_CONTENT);
            intent.setType("image/*");
            intent.addCategory(Intent.CATEGORY_OPENABLE);
        }

        try {
            startActivityForResult(intent, REQ_GALLERY);
        } catch (Exception ex) {
            deliver("", "LOAD_FAILED");
        }
    }

    private void launchCameraIntent() {
        Intent intent = new Intent(MediaStore.ACTION_IMAGE_CAPTURE);
        if (intent.resolveActivity(getPackageManager()) == null) {
            deliver("", "NO_CAMERA");
            return;
        }

        try {
            File captureFile = HablaConmigoTempPhotoProvider.getCaptureFile(this);
            if (captureFile.exists()) {
                captureFile.delete();
            }
            captureFile.createNewFile();

            Uri outputUri = HablaConmigoTempPhotoProvider.getCaptureUri(this);
            intent.putExtra(MediaStore.EXTRA_OUTPUT, outputUri);
            intent.addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION | Intent.FLAG_GRANT_READ_URI_PERMISSION);
            intent.setClipData(ClipData.newRawUri("capture", outputUri));

            startActivityForResult(intent, REQ_CAMERA);
        } catch (Exception ex) {
            deliver("", "FALLBACK_WEBCAM");
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);

        File captureFile = HablaConmigoTempPhotoProvider.getCaptureFile(this);
        if (resultCode != RESULT_OK) {
            if (captureFile.exists()) captureFile.delete();
            deliver("", "CANCELLED");
            return;
        }

        try {
            if (requestCode == REQ_GALLERY) {
                Uri selectedUri = data != null ? data.getData() : null;
                if (selectedUri == null) {
                    deliver("", "LOAD_FAILED");
                    return;
                }
                String outPath = decodeNormalizeAndSaveFromUri(selectedUri, sMaxDimension);
                deliver(outPath != null ? outPath : "", outPath != null ? "" : "LOAD_FAILED");
                return;
            }

            if (requestCode == REQ_CAMERA) {
                String outPath = null;
                if (captureFile.exists() && captureFile.length() > 0) {
                    outPath = decodeNormalizeAndSaveFromFile(captureFile, sMaxDimension);
                } else if (data != null && data.getExtras() != null) {
                    Object raw = data.getExtras().get("data");
                    if (raw instanceof Bitmap) {
                        outPath = normalizeAndSaveBitmap((Bitmap) raw, ExifInterface.ORIENTATION_NORMAL, sMaxDimension);
                    }
                }
                if (captureFile.exists()) captureFile.delete();
                deliver(outPath != null ? outPath : "", outPath != null ? "" : "LOAD_FAILED");
                return;
            }

            deliver("", "LOAD_FAILED");
        } catch (Exception ex) {
            if (captureFile.exists()) captureFile.delete();
            deliver("", "LOAD_FAILED");
        }
    }

    private String decodeNormalizeAndSaveFromUri(Uri uri, int maxDim) {
        int orientation = readExifOrientationFromUri(uri);

        BitmapFactory.Options bounds = new BitmapFactory.Options();
        bounds.inJustDecodeBounds = true;
        try (InputStream s = getContentResolver().openInputStream(uri)) {
            if (s == null) return null;
            BitmapFactory.decodeStream(s, null, bounds);
        } catch (Exception ex) {
            return null;
        }

        BitmapFactory.Options decodeOpts = new BitmapFactory.Options();
        decodeOpts.inSampleSize = computeSampleSize(bounds.outWidth, bounds.outHeight, maxDim * 2);
        Bitmap bitmap = null;
        try (InputStream s = getContentResolver().openInputStream(uri)) {
            if (s == null) return null;
            bitmap = BitmapFactory.decodeStream(s, null, decodeOpts);
        } catch (Exception ex) {
            return null;
        }

        if (bitmap == null) return null;
        return normalizeAndSaveBitmap(bitmap, orientation, maxDim);
    }

    private String decodeNormalizeAndSaveFromFile(File file, int maxDim) {
        int orientation = readExifOrientationFromFile(file.getAbsolutePath());

        BitmapFactory.Options bounds = new BitmapFactory.Options();
        bounds.inJustDecodeBounds = true;
        BitmapFactory.decodeFile(file.getAbsolutePath(), bounds);

        BitmapFactory.Options decodeOpts = new BitmapFactory.Options();
        decodeOpts.inSampleSize = computeSampleSize(bounds.outWidth, bounds.outHeight, maxDim * 2);
        Bitmap bitmap = BitmapFactory.decodeFile(file.getAbsolutePath(), decodeOpts);
        if (bitmap == null) return null;
        return normalizeAndSaveBitmap(bitmap, orientation, maxDim);
    }

    private String normalizeAndSaveBitmap(Bitmap source, int exifOrientation, int maxDim) {
        Bitmap oriented = applyExifOrientation(source, exifOrientation);
        if (oriented != source) {
            source.recycle();
        }

        Bitmap finalBitmap = resizeIfNeeded(oriented, maxDim);
        if (finalBitmap != oriented) {
            oriented.recycle();
        }

        File outFile = new File(getCacheDir(), "hc_media_" + System.currentTimeMillis() + ".png");
        try (FileOutputStream fos = new FileOutputStream(outFile)) {
            if (!finalBitmap.compress(Bitmap.CompressFormat.PNG, 100, fos)) {
                return null;
            }
            fos.flush();
            return outFile.getAbsolutePath();
        } catch (Exception ex) {
            if (outFile.exists()) outFile.delete();
            return null;
        } finally {
            finalBitmap.recycle();
        }
    }

    private int readExifOrientationFromUri(Uri uri) {
        try (InputStream s = getContentResolver().openInputStream(uri)) {
            if (s == null) return ExifInterface.ORIENTATION_NORMAL;
            ExifInterface exif = new ExifInterface(s);
            return exif.getAttributeInt(ExifInterface.TAG_ORIENTATION, ExifInterface.ORIENTATION_NORMAL);
        } catch (Exception ex) {
            return ExifInterface.ORIENTATION_NORMAL;
        }
    }

    private int readExifOrientationFromFile(String path) {
        try {
            ExifInterface exif = new ExifInterface(path);
            return exif.getAttributeInt(ExifInterface.TAG_ORIENTATION, ExifInterface.ORIENTATION_NORMAL);
        } catch (Exception ex) {
            return ExifInterface.ORIENTATION_NORMAL;
        }
    }

    private static Bitmap applyExifOrientation(Bitmap source, int orientation) {
        Matrix matrix = new Matrix();
        switch (orientation) {
            case ExifInterface.ORIENTATION_FLIP_HORIZONTAL:
                matrix.setScale(-1f, 1f);
                break;
            case ExifInterface.ORIENTATION_ROTATE_180:
                matrix.setRotate(180f);
                break;
            case ExifInterface.ORIENTATION_FLIP_VERTICAL:
                matrix.setScale(1f, -1f);
                break;
            case ExifInterface.ORIENTATION_TRANSPOSE:
                matrix.setRotate(90f);
                matrix.postScale(-1f, 1f);
                break;
            case ExifInterface.ORIENTATION_ROTATE_90:
                matrix.setRotate(90f);
                break;
            case ExifInterface.ORIENTATION_TRANSVERSE:
                matrix.setRotate(270f);
                matrix.postScale(-1f, 1f);
                break;
            case ExifInterface.ORIENTATION_ROTATE_270:
                matrix.setRotate(270f);
                break;
            default:
                return source;
        }

        try {
            return Bitmap.createBitmap(source, 0, 0, source.getWidth(), source.getHeight(), matrix, true);
        } catch (Exception ex) {
            return source;
        }
    }

    private static Bitmap resizeIfNeeded(Bitmap source, int maxDim) {
        int w = source.getWidth();
        int h = source.getHeight();
        if (w <= maxDim && h <= maxDim) return source;

        float scale = Math.min((float) maxDim / w, (float) maxDim / h);
        int dstW = Math.max(1, Math.round(w * scale));
        int dstH = Math.max(1, Math.round(h * scale));
        return Bitmap.createScaledBitmap(source, dstW, dstH, true);
    }

    private static int computeSampleSize(int width, int height, int reqSize) {
        int sample = 1;
        if (height > reqSize || width > reqSize) {
            int halfH = height / 2;
            int halfW = width / 2;
            while ((halfH / sample) >= reqSize && (halfW / sample) >= reqSize) {
                sample *= 2;
            }
        }
        return Math.max(1, sample);
    }

    private void deliver(String filePath, String errorCode) {
        Callback cb = sCallback;
        sCallback = null;
        if (cb != null) {
            cb.onResult(filePath != null ? filePath : "", errorCode != null ? errorCode : "");
        }
        finish();
    }
}
