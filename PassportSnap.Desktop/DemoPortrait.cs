using SkiaSharp;

namespace PassportSnap.Desktop;

/// <summary>Builds the illustrated portrait used for the built-in demo and screenshots.</summary>
public static class DemoPortrait
{
    public static SKBitmap Create(int width = 1500, int height = 2000)
    {
        var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(new SKColor(232, 235, 239));
        float w = width, h = height;
        float cx = w * 0.5f;

        // Background: soft studio gradient with a light falloff towards the edges.
        using (var bg = new SKPaint())
        {
            bg.Shader = SKShader.CreateLinearGradient(
                new SKPoint(0, 0), new SKPoint(w * 0.2f, h),
                new[] { new SKColor(240, 242, 245), new SKColor(214, 218, 224) },
                new[] { 0f, 1f }, SKShaderTileMode.Clamp);
            canvas.DrawRect(SKRect.Create(0, 0, w, h), bg);
        }
        using (var vignette = new SKPaint())
        {
            vignette.Shader = SKShader.CreateRadialGradient(
                new SKPoint(cx, h * 0.34f), w * 0.62f,
                new[] { new SKColor(255, 255, 255, 90), new SKColor(120, 128, 140, 40) },
                new[] { 0.35f, 1f }, SKShaderTileMode.Clamp);
            canvas.DrawRect(SKRect.Create(0, 0, w, h), vignette);
        }

        var skinLight = new SKColor(232, 195, 166);
        var skinMid = new SKColor(214, 173, 141);
        var skinDeep = new SKColor(178, 136, 108);
        var hairDark = new SKColor(46, 39, 34);
        var hairMid = new SKColor(70, 58, 49);
        var suitDark = new SKColor(33, 42, 58);
        var suitMid = new SKColor(48, 60, 80);

        // Shoulders and suit.
        using (var suit = new SKPaint { IsAntialias = true })
        {
            suit.Shader = SKShader.CreateLinearGradient(
                new SKPoint(cx - w * 0.45f, 0), new SKPoint(cx + w * 0.45f, 0),
                new[] { suitDark, suitMid, suitDark }, new[] { 0f, 0.48f, 1f }, SKShaderTileMode.Clamp);
            using var path = new SKPath();
            path.MoveTo(cx - w * 0.50f, h);
            path.CubicTo(cx - w * 0.46f, h * 0.845f, cx - w * 0.24f, h * 0.790f, cx - w * 0.095f, h * 0.775f);
            path.LineTo(cx + w * 0.095f, h * 0.775f);
            path.CubicTo(cx + w * 0.24f, h * 0.790f, cx + w * 0.46f, h * 0.845f, cx + w * 0.50f, h);
            path.Close();
            canvas.DrawPath(path, suit);
        }

        // Shirt collar.
        using (var shirt = new SKPaint { IsAntialias = true, Color = new SKColor(238, 240, 243) })
        {
            using var path = new SKPath();
            path.MoveTo(cx - w * 0.095f, h * 0.776f);
            path.LineTo(cx, h * 0.845f);
            path.LineTo(cx + w * 0.095f, h * 0.776f);
            path.LineTo(cx + w * 0.052f, h * 0.772f);
            path.LineTo(cx, h * 0.812f);
            path.LineTo(cx - w * 0.052f, h * 0.772f);
            path.Close();
            canvas.DrawPath(path, shirt);
        }

        // Neck.
        using (var neck = new SKPaint { IsAntialias = true })
        {
            neck.Shader = SKShader.CreateLinearGradient(
                new SKPoint(cx - w * 0.08f, 0), new SKPoint(cx + w * 0.08f, 0),
                new[] { skinDeep, skinMid, skinDeep }, new[] { 0f, 0.45f, 1f }, SKShaderTileMode.Clamp);
            var rect = SKRect.Create(cx - w * 0.072f, h * 0.585f, w * 0.144f, h * 0.215f);
            canvas.DrawRoundRect(rect, w * 0.045f, w * 0.045f, neck);
        }

        // Head.
        float headTop = h * 0.145f;
        float chin = h * 0.618f;
        float halfW = w * 0.175f;
        using (var face = new SKPaint { IsAntialias = true })
        {
            face.Shader = SKShader.CreateLinearGradient(
                new SKPoint(cx - halfW, headTop), new SKPoint(cx + halfW * 0.7f, chin),
                new[] { skinMid, skinLight, skinLight },
                new[] { 0f, 0.45f, 1f }, SKShaderTileMode.Clamp);
            using var path = new SKPath();
            path.MoveTo(cx - halfW, h * 0.315f);
            path.CubicTo(cx - halfW * 1.02f, headTop + h * 0.035f, cx - halfW * 0.55f, headTop - h * 0.012f, cx, headTop - h * 0.012f);
            path.CubicTo(cx + halfW * 0.55f, headTop - h * 0.012f, cx + halfW * 1.02f, headTop + h * 0.035f, cx + halfW, h * 0.315f);
            path.CubicTo(cx + halfW * 0.99f, h * 0.455f, cx + halfW * 0.80f, h * 0.545f, cx + halfW * 0.34f, chin - h * 0.012f);
            path.CubicTo(cx + halfW * 0.16f, chin + h * 0.004f, cx - halfW * 0.16f, chin + h * 0.004f, cx - halfW * 0.34f, chin - h * 0.012f);
            path.CubicTo(cx - halfW * 0.80f, h * 0.545f, cx - halfW * 0.99f, h * 0.455f, cx - halfW, h * 0.315f);
            path.Close();
            canvas.DrawPath(path, face);
        }

        // Ears.
        using (var ear = new SKPaint { IsAntialias = true, Color = skinMid })
        {
            canvas.DrawOval(new SKRect(cx - halfW * 1.06f, h * 0.345f, cx - halfW * 0.90f, h * 0.425f), ear);
            canvas.DrawOval(new SKRect(cx + halfW * 0.90f, h * 0.345f, cx + halfW * 1.06f, h * 0.425f), ear);
        }

        // Hair: crown plus temples.
        using (var hairPaint = new SKPaint { IsAntialias = true })
        {
            hairPaint.Shader = SKShader.CreateLinearGradient(
                new SKPoint(cx - halfW, headTop), new SKPoint(cx + halfW, headTop + h * 0.14f),
                new[] { hairDark, hairMid, hairDark }, new[] { 0f, 0.5f, 1f }, SKShaderTileMode.Clamp);
            using var path = new SKPath();
            path.MoveTo(cx - halfW * 1.03f, h * 0.345f);
            path.CubicTo(cx - halfW * 1.10f, headTop - h * 0.045f, cx + halfW * 1.10f, headTop - h * 0.045f, cx + halfW * 1.03f, h * 0.345f);
            path.CubicTo(cx + halfW * 1.02f, h * 0.300f, cx + halfW * 0.98f, h * 0.268f, cx + halfW * 0.80f, h * 0.250f);
            path.CubicTo(cx + halfW * 0.50f, h * 0.228f, cx + halfW * 0.16f, h * 0.226f, cx, h * 0.232f);
            path.CubicTo(cx - halfW * 0.16f, h * 0.226f, cx - halfW * 0.50f, h * 0.228f, cx - halfW * 0.80f, h * 0.250f);
            path.CubicTo(cx - halfW * 0.98f, h * 0.268f, cx - halfW * 1.02f, h * 0.300f, cx - halfW * 1.03f, h * 0.345f);
            path.Close();
            canvas.DrawPath(path, hairPaint);

            // Side hair down to the ears so the cap reads as hair, not a band.
            using var side = new SKPath();
            side.MoveTo(cx - halfW * 1.00f, h * 0.330f);
            side.CubicTo(cx - halfW * 1.05f, h * 0.380f, cx - halfW * 1.02f, h * 0.410f, cx - halfW * 0.97f, h * 0.420f);
            side.LineTo(cx - halfW * 0.88f, h * 0.415f);
            side.CubicTo(cx - halfW * 0.92f, h * 0.380f, cx - halfW * 0.94f, h * 0.350f, cx - halfW * 0.93f, h * 0.330f);
            side.Close();
            canvas.DrawPath(side, hairPaint);
            using var side2 = new SKPath();
            side2.MoveTo(cx + halfW * 1.00f, h * 0.330f);
            side2.CubicTo(cx + halfW * 1.05f, h * 0.380f, cx + halfW * 1.02f, h * 0.410f, cx + halfW * 0.97f, h * 0.420f);
            side2.LineTo(cx + halfW * 0.88f, h * 0.415f);
            side2.CubicTo(cx + halfW * 0.92f, h * 0.380f, cx + halfW * 0.94f, h * 0.350f, cx + halfW * 0.93f, h * 0.330f);
            side2.Close();
            canvas.DrawPath(side2, hairPaint);
        }

        float eyeY = h * 0.372f;
        float eyeDx = halfW * 0.44f;
        float eyeW = halfW * 0.30f;
        float eyeH = h * 0.0125f;

        // Brows.
        using (var brow = new SKPaint
        {
            IsAntialias = true, Color = hairDark, Style = SKPaintStyle.Stroke,
            StrokeWidth = h * 0.0072f, StrokeCap = SKStrokeCap.Round,
        })
        {
            using var path = new SKPath();
            path.MoveTo(cx - eyeDx - eyeW * 1.05f, eyeY - h * 0.030f);
            path.QuadTo(cx - eyeDx, eyeY - h * 0.041f, cx - eyeDx + eyeW * 1.05f, eyeY - h * 0.031f);
            canvas.DrawPath(path, brow);
            using var path2 = new SKPath();
            path2.MoveTo(cx + eyeDx - eyeW * 1.05f, eyeY - h * 0.031f);
            path2.QuadTo(cx + eyeDx, eyeY - h * 0.041f, cx + eyeDx + eyeW * 1.05f, eyeY - h * 0.030f);
            canvas.DrawPath(path2, brow);
        }

        // Eyes: almond white, iris, pupil, highlight, upper lid.
        foreach (float dx in new[] { -eyeDx, eyeDx })
        {
            float ex = cx + dx;
            using var white = new SKPaint { IsAntialias = true, Color = new SKColor(250, 249, 247) };
            using var almond = new SKPath();
            almond.MoveTo(ex - eyeW, eyeY);
            almond.QuadTo(ex, eyeY - eyeH * 1.85f, ex + eyeW, eyeY);
            almond.QuadTo(ex, eyeY + eyeH * 1.35f, ex - eyeW, eyeY);
            almond.Close();
            canvas.DrawPath(almond, white);

            using var iris = new SKPaint { IsAntialias = true, Color = new SKColor(96, 72, 52) };
            canvas.DrawCircle(ex, eyeY, eyeH * 1.15f, iris);
            using var pupil = new SKPaint { IsAntialias = true, Color = new SKColor(28, 22, 18) };
            canvas.DrawCircle(ex, eyeY, eyeH * 0.62f, pupil);
            using var glint = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 225) };
            canvas.DrawCircle(ex - eyeH * 0.45f, eyeY - eyeH * 0.5f, eyeH * 0.30f, glint);

            using var lid = new SKPaint
            {
                IsAntialias = true, Color = new SKColor(58, 46, 40), Style = SKPaintStyle.Stroke,
                StrokeWidth = h * 0.0035f, StrokeCap = SKStrokeCap.Round,
            };
            using var lidPath = new SKPath();
            lidPath.MoveTo(ex - eyeW, eyeY);
            lidPath.QuadTo(ex, eyeY - eyeH * 1.85f, ex + eyeW, eyeY);
            canvas.DrawPath(lidPath, lid);
        }

        // Nose: soft shading, no hard outline.
        using (var nose = new SKPaint { IsAntialias = true })
        {
            nose.Shader = SKShader.CreateLinearGradient(
                new SKPoint(cx, eyeY), new SKPoint(cx + halfW * 0.16f, h * 0.475f),
                new[] { new SKColor(150, 110, 86, 0), new SKColor(150, 110, 86, 110) },
                null, SKShaderTileMode.Clamp);
            using var path = new SKPath();
            path.MoveTo(cx + halfW * 0.02f, eyeY + h * 0.004f);
            path.CubicTo(cx + halfW * 0.10f, h * 0.430f, cx + halfW * 0.13f, h * 0.468f, cx + halfW * 0.055f, h * 0.480f);
            path.CubicTo(cx + halfW * 0.02f, h * 0.486f, cx - halfW * 0.02f, h * 0.484f, cx - halfW * 0.045f, h * 0.478f);
            path.CubicTo(cx - halfW * 0.10f, h * 0.470f, cx - halfW * 0.08f, h * 0.450f, cx - halfW * 0.04f, h * 0.430f);
            path.Close();
            canvas.DrawPath(path, nose);
            using var nostril = new SKPaint { IsAntialias = true, Color = new SKColor(140, 100, 80, 120) };
            canvas.DrawOval(new SKRect(cx - halfW * 0.075f, h * 0.477f, cx - halfW * 0.025f, h * 0.484f), nostril);
            canvas.DrawOval(new SKRect(cx + halfW * 0.025f, h * 0.477f, cx + halfW * 0.075f, h * 0.484f), nostril);
        }

        // Mouth: closed, neutral, upper and lower lip.
        float mouthY = h * 0.535f;
        float mouthW = halfW * 0.34f;
        using (var lips = new SKPaint { IsAntialias = true, Color = new SKColor(186, 116, 108) })
        {
            using var upper = new SKPath();
            upper.MoveTo(cx - mouthW, mouthY);
            upper.QuadTo(cx - mouthW * 0.45f, mouthY - h * 0.011f, cx, mouthY - h * 0.004f);
            upper.QuadTo(cx + mouthW * 0.45f, mouthY - h * 0.011f, cx + mouthW, mouthY);
            upper.QuadTo(cx, mouthY + h * 0.004f, cx - mouthW, mouthY);
            upper.Close();
            canvas.DrawPath(upper, lips);
        }
        using (var lower = new SKPaint { IsAntialias = true, Color = new SKColor(199, 133, 122) })
        {
            using var path = new SKPath();
            path.MoveTo(cx - mouthW, mouthY);
            path.QuadTo(cx, mouthY + h * 0.021f, cx + mouthW, mouthY);
            path.QuadTo(cx, mouthY + h * 0.004f, cx - mouthW, mouthY);
            path.Close();
            canvas.DrawPath(path, lower);
        }

        // Cheek and jaw shading.
        using (var shade = new SKPaint { IsAntialias = true })
        {
            shade.Shader = SKShader.CreateRadialGradient(
                new SKPoint(cx, chin + h * 0.006f), halfW * 0.95f,
                new[] { new SKColor(140, 100, 78, 90), new SKColor(140, 100, 78, 0) },
                null, SKShaderTileMode.Clamp);
            canvas.DrawOval(new SKRect(cx - halfW * 1.1f, chin - h * 0.05f, cx + halfW * 1.1f, chin + h * 0.045f), shade);
            shade.Shader = SKShader.CreateRadialGradient(
                new SKPoint(cx - halfW * 0.62f, h * 0.455f), halfW * 0.55f,
                new[] { new SKColor(206, 142, 120, 55), new SKColor(206, 142, 120, 0) },
                null, SKShaderTileMode.Clamp);
            canvas.DrawCircle(cx - halfW * 0.62f, h * 0.455f, halfW * 0.55f, shade);
            canvas.DrawCircle(cx + halfW * 0.62f, h * 0.455f, halfW * 0.55f, shade);
        }

        return bmp;
    }
}
