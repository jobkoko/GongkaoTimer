using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using GongkaoTimer.Models;
using GongkaoTimer.Services;

namespace GongkaoTimer.Controls
{
    /// <summary>
    /// Silent 60fps physics-driven confetti fireworks + frosted-glass "你真棒！" badge.
    /// Click-through (IsHitTestVisible = false) just like the macOS SwiftUI Canvas overlay.
    /// </summary>
    public class CelebrationOverlay : Grid
    {
        private enum ShapeKind { Ribbon, Circle, Star, Diamond }

        private struct ConfettiParticle
        {
            public double OriginXFraction;
            public double OriginYFraction;
            public double Vx;
            public double Vy;
            public double Gravity;
            public double Drag;
            public double WobbleFreq;
            public double WobbleAmp;
            public double RotationSpeed;
            public double InitialRotation;
            public double FlipSpeed;
            public double FlipPhase;
            public double Width;
            public double Height;
            public Color Color;
            public ShapeKind Shape;
            public double Delay;
        }

        private class ParticleCanvas : FrameworkElement
        {
            private List<ConfettiParticle> _particles = new List<ConfettiParticle>();
            private DateTime _startedAtUtc;
            private bool _isCompact;
            private bool _active;
            private const double TotalDuration = 2.9;

            private static readonly SolidColorBrush RingBaseBrush = new SolidColorBrush(Color.FromRgb(255, 199, 77));

            public void Start(List<ConfettiParticle> particles, DateTime startedAtUtc, bool isCompact)
            {
                _particles = particles;
                _startedAtUtc = startedAtUtc;
                _isCompact = isCompact;
                _active = true;
                InvalidateVisual();
            }

            public void Stop()
            {
                _active = false;
                _particles = new List<ConfettiParticle>();
                InvalidateVisual();
            }

            public bool Tick()
            {
                if (!_active) return false;
                double elapsed = (DateTime.UtcNow - _startedAtUtc).TotalSeconds;
                if (elapsed > TotalDuration)
                {
                    Stop();
                    return false;
                }
                InvalidateVisual();
                return true;
            }

            protected override void OnRender(DrawingContext dc)
            {
                if (!_active || ActualWidth <= 0 || ActualHeight <= 0) return;

                double elapsed = (DateTime.UtcNow - _startedAtUtc).TotalSeconds;
                if (elapsed < 0 || elapsed > TotalDuration) return;

                double w = ActualWidth;
                double h = ActualHeight;

                // Subtle expanding firework glow ring at burst start
                if (elapsed < 0.75)
                {
                    double ringT = elapsed / 0.75;
                    double eased = 1.0 - Math.Pow(1.0 - ringT, 3.0);
                    double alpha = (1.0 - ringT) * 0.28;
                    double maxR = Math.Min(w, h) * (_isCompact ? 0.55 : 0.34);
                    double r = maxR * eased;
                    var center = new Point(w * 0.5, h * (_isCompact ? 0.5 : 0.34));
                    var ringColor = Color.FromArgb((byte)(alpha * 255), 255, 199, 77);
                    var pen = new Pen(new SolidColorBrush(ringColor), Math.Max(1.0, (1.0 - ringT) * 3.0));
                    dc.DrawEllipse(null, pen, center, r, r);
                }

                // Draw confetti particles
                for (int i = 0; i < _particles.Count; i++)
                {
                    ConfettiParticle p = _particles[i];
                    double t = elapsed - p.Delay;
                    if (t <= 0) continue;

                    double life = TotalDuration - p.Delay;
                    double progress = Math.Min(1.0, t / Math.Max(0.2, life));

                    double damping = (1.0 - Math.Exp(-p.Drag * t)) / p.Drag;
                    double x = w * p.OriginXFraction
                        + p.Vx * damping
                        + Math.Sin(t * p.WobbleFreq + p.FlipPhase) * p.WobbleAmp * Math.Min(1.0, t * 1.4);
                    double y = h * p.OriginYFraction
                        + p.Vy * damping
                        + 0.5 * p.Gravity * t * t;

                    double fadeIn = Math.Min(1.0, t * 14.0);
                    double fadeOut = progress > 0.62 ? Math.Max(0.0, 1.0 - (progress - 0.62) / 0.38) : 1.0;
                    double opacity = fadeIn * fadeOut;
                    if (opacity <= 0.01) continue;

                    double angleDeg = (p.InitialRotation + p.RotationSpeed * t) * 180.0 / Math.PI;
                    double flipScale = 0.28 + 0.72 * Math.Abs(Math.Cos(t * p.FlipSpeed + p.FlipPhase));

                    var brush = new SolidColorBrush(Color.FromArgb((byte)(opacity * 255), p.Color.R, p.Color.G, p.Color.B));

                    var group = new TransformGroup();
                    group.Children.Add(new ScaleTransform(flipScale, 1.0));
                    group.Children.Add(new RotateTransform(angleDeg));
                    group.Children.Add(new TranslateTransform(x, y));

                    dc.PushTransform(group);

                    switch (p.Shape)
                    {
                        case ShapeKind.Ribbon:
                            double cr = Math.Min(p.Width, p.Height) * 0.35;
                            dc.DrawRoundedRectangle(brush, null, new Rect(-p.Width / 2.0, -p.Height / 2.0, p.Width, p.Height), cr, cr);
                            break;
                        case ShapeKind.Circle:
                            double r = Math.Min(p.Width, p.Height) / 2.0;
                            dc.DrawEllipse(brush, null, new Point(0, 0), r, r);
                            break;
                        case ShapeKind.Diamond:
                            var dg = CreateDiamond(p.Width * 0.5, p.Height * 0.5);
                            dc.DrawGeometry(brush, null, dg);
                            break;
                        case ShapeKind.Star:
                            var sg = CreateFourPointStar(Math.Max(p.Width, p.Height) * 0.6);
                            dc.DrawGeometry(brush, null, sg);
                            break;
                    }

                    dc.Pop();
                }
            }

            private static StreamGeometry CreateDiamond(double hw, double hh)
            {
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(0, -hh), true, true);
                    ctx.LineTo(new Point(hw, 0), true, false);
                    ctx.LineTo(new Point(0, hh), true, false);
                    ctx.LineTo(new Point(-hw, 0), true, false);
                }
                g.Freeze();
                return g;
            }

            private static StreamGeometry CreateFourPointStar(double radius)
            {
                double inner = radius * 0.32;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    for (int i = 0; i < 8; i++)
                    {
                        double angle = i * Math.PI / 4.0;
                        double r = (i % 2 == 0) ? radius : inner;
                        var pt = new Point(Math.Cos(angle) * r, Math.Sin(angle) * r);
                        if (i == 0) ctx.BeginFigure(pt, true, true);
                        else ctx.LineTo(pt, true, false);
                    }
                }
                g.Freeze();
                return g;
            }
        }

        private readonly bool _isCompact;
        private readonly ParticleCanvas _canvas;
        private readonly ContentPresenter _badgeHost;
        private bool _isRenderingHooked;
        private static readonly Random Rng = new Random();

        public CelebrationOverlay(bool isCompact)
        {
            _isCompact = isCompact;
            IsHitTestVisible = false;
            ClipToBounds = true;
            Visibility = Visibility.Collapsed;

            _canvas = new ParticleCanvas();
            _badgeHost = new ContentPresenter
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = isCompact ? VerticalAlignment.Center : VerticalAlignment.Top,
                Margin = isCompact ? new Thickness(0) : new Thickness(0, 68, 0, 0)
            };

            Children.Add(_canvas);
            Children.Add(_badgeHost);
        }

        public void Show(CelebrationEvent ev)
        {
            if (ev == null) return;
            Visibility = Visibility.Visible;

            var particles = GenerateParticles(_isCompact);
            _canvas.Start(particles, ev.StartedAtUtc, _isCompact);

            var badge = BuildBadge(ev);
            var scale = new ScaleTransform(0.75, 0.75);
            badge.RenderTransformOrigin = new Point(0.5, 0.5);
            badge.RenderTransform = scale;
            badge.Opacity = 0.0;
            _badgeHost.Content = badge;

            // Spring-like pop-in
            var easeOut = new BackEase { Amplitude = 0.45, EasingMode = EasingMode.EaseOut };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.75, 1.0, TimeSpan.FromMilliseconds(380)) { EasingFunction = easeOut });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.75, 1.0, TimeSpan.FromMilliseconds(380)) { EasingFunction = easeOut });

            var opacityAnim = new DoubleAnimationUsingKeyFrames();
            opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200))));
            opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2250))));
            opacityAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2700))));
            badge.BeginAnimation(UIElement.OpacityProperty, opacityAnim);

            if (!_isRenderingHooked)
            {
                CompositionTarget.Rendering += OnCompositionRendering;
                _isRenderingHooked = true;
            }
        }

        public void Hide()
        {
            UnhookRendering();
            _canvas.Stop();
            _badgeHost.Content = null;
            Visibility = Visibility.Collapsed;
        }

        private void OnCompositionRendering(object sender, EventArgs e)
        {
            if (!_canvas.Tick())
            {
                Hide();
            }
        }

        private void UnhookRendering()
        {
            if (_isRenderingHooked)
            {
                CompositionTarget.Rendering -= OnCompositionRendering;
                _isRenderingHooked = false;
            }
        }

        private Border BuildBadge(CelebrationEvent ev)
        {
            var gradSparkle = new LinearGradientBrush(
                Color.FromRgb(255, 173, 46),
                Color.FromRgb(250, 92, 138),
                new Point(0, 0),
                new Point(1, 1)
            );

            if (_isCompact)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var icon = Icons.Filled(Icons.Sparkles, 13, gradSparkle);
                icon.Margin = new Thickness(0, 0, 6, 0);
                var title = new TextBlock
                {
                    Text = ev.Headline,
                    FontFamily = ThemeManager.UiFont,
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = ThemeManager.Brush(ThemeManager.TextPrimary),
                    VerticalAlignment = VerticalAlignment.Center
                };
                row.Children.Add(icon);
                row.Children.Add(title);

                var borderGrad = new LinearGradientBrush(
                    Color.FromArgb(166, 255, 194, 71),
                    Color.FromArgb(140, 250, 112, 158),
                    new Point(0, 0),
                    new Point(1, 1)
                );

                return new Border
                {
                    Child = row,
                    Padding = new Thickness(14, 7, 14, 7),
                    CornerRadius = new CornerRadius(18),
                    Background = ThemeManager.Brush(ThemeManager.BadgeBg),
                    BorderBrush = borderGrad,
                    BorderThickness = new Thickness(1.2),
                    Effect = new DropShadowEffect
                    {
                        Color = Colors.Black,
                        Opacity = 0.14,
                        BlurRadius = 12,
                        ShadowDepth = 3,
                        Direction = 270
                    }
                };
            }
            else
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

                var circleBg = new LinearGradientBrush(
                    Color.FromArgb(62, 255, 194, 66),
                    Color.FromArgb(52, 250, 102, 148),
                    new Point(0, 0),
                    new Point(1, 1)
                );
                var circle = new Border
                {
                    Width = 38,
                    Height = 38,
                    CornerRadius = new CornerRadius(19),
                    Background = circleBg,
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = Icons.Filled(Icons.Sparkles, 18, gradSparkle)
                };

                var textCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                textCol.Children.Add(new TextBlock
                {
                    Text = ev.Headline,
                    FontFamily = ThemeManager.UiFont,
                    FontSize = 18.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = ThemeManager.Brush(ThemeManager.TextPrimary)
                });
                if (!string.IsNullOrEmpty(ev.Subtitle))
                {
                    textCol.Children.Add(new TextBlock
                    {
                        Text = ev.Subtitle,
                        FontFamily = ThemeManager.UiFont,
                        FontSize = 12,
                        Foreground = ThemeManager.Brush(ThemeManager.TextSecondary),
                        Margin = new Thickness(0, 2, 0, 0)
                    });
                }

                row.Children.Add(circle);
                row.Children.Add(textCol);

                var borderGrad = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1)
                };
                borderGrad.GradientStops.Add(new GradientStop(Color.FromArgb(178, 255, 199, 77), 0.0));
                borderGrad.GradientStops.Add(new GradientStop(Color.FromArgb(140, 250, 112, 158), 0.5));
                borderGrad.GradientStops.Add(new GradientStop(Color.FromArgb(140, 97, 168, 255), 1.0));

                return new Border
                {
                    Child = row,
                    Padding = new Thickness(20, 12, 22, 12),
                    CornerRadius = new CornerRadius(32),
                    Background = ThemeManager.Brush(ThemeManager.BadgeBg),
                    BorderBrush = borderGrad,
                    BorderThickness = new Thickness(1.25),
                    Effect = new DropShadowEffect
                    {
                        Color = Colors.Black,
                        Opacity = 0.14,
                        BlurRadius = 20,
                        ShadowDepth = 6,
                        Direction = 270
                    }
                };
            }
        }

        private static double RandRange(double min, double max)
        {
            return min + Rng.NextDouble() * (max - min);
        }

        private static List<ConfettiParticle> GenerateParticles(bool isCompact)
        {
            Color[] palette = new[]
            {
                Color.FromRgb(255, 107, 122), // coral rose
                Color.FromRgb(255, 194, 61),  // warm gold
                Color.FromRgb(66, 194, 158),  // fresh mint
                Color.FromRgb(82, 153, 255),  // sky blue
                Color.FromRgb(184, 122, 250), // soft lavender
                Color.FromRgb(255, 148, 71)   // peach orange
            };
            ShapeKind[] shapes = new[] { ShapeKind.Ribbon, ShapeKind.Ribbon, ShapeKind.Circle, ShapeKind.Star, ShapeKind.Diamond };

            int count = isCompact ? 34 : 96;
            var result = new List<ConfettiParticle>(count);

            for (int i = 0; i < count; i++)
            {
                int group = i % 3;
                double originX, originY, angle, speed, delay;

                if (isCompact)
                {
                    originX = 0.5;
                    originY = 0.55;
                    angle = RandRange(-Math.PI, 0);
                    speed = RandRange(95, 240);
                    delay = RandRange(0, 0.08);
                }
                else if (group == 0)
                {
                    originX = 0.5 + RandRange(-0.04, 0.04);
                    originY = 0.34 + RandRange(-0.03, 0.03);
                    angle = RandRange(0, 2.0 * Math.PI);
                    speed = RandRange(180, 470);
                    delay = RandRange(0, 0.07);
                }
                else if (group == 1)
                {
                    originX = 0.14;
                    originY = 0.78;
                    angle = RandRange(-0.42 * Math.PI, -0.16 * Math.PI);
                    speed = RandRange(380, 690);
                    delay = RandRange(0.05, 0.16);
                }
                else
                {
                    originX = 0.86;
                    originY = 0.78;
                    angle = RandRange(-0.84 * Math.PI, -0.58 * Math.PI);
                    speed = RandRange(380, 690);
                    delay = RandRange(0.05, 0.16);
                }

                ShapeKind shape = shapes[Rng.Next(shapes.Length)];
                double baseSize = isCompact ? RandRange(4.5, 7.5) : RandRange(6.5, 11.5);
                double pw = shape == ShapeKind.Ribbon ? baseSize * 1.45 : baseSize;
                double ph = shape == ShapeKind.Ribbon ? baseSize * 0.62 : baseSize;

                result.Add(new ConfettiParticle
                {
                    OriginXFraction = originX,
                    OriginYFraction = originY,
                    Vx = Math.Cos(angle) * speed,
                    Vy = Math.Sin(angle) * speed,
                    Gravity = isCompact ? RandRange(220, 340) : RandRange(280, 430),
                    Drag = RandRange(1.35, 2.15),
                    WobbleFreq = RandRange(4.0, 8.5),
                    WobbleAmp = isCompact ? RandRange(6, 14) : RandRange(14, 32),
                    RotationSpeed = RandRange(-6.5, 6.5),
                    InitialRotation = RandRange(0, 2.0 * Math.PI),
                    FlipSpeed = RandRange(5.5, 11.0),
                    FlipPhase = RandRange(0, 2.0 * Math.PI),
                    Width = pw,
                    Height = ph,
                    Color = palette[Rng.Next(palette.Length)],
                    Shape = shape,
                    Delay = delay
                });
            }
            return result;
        }
    }
}
