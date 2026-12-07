import SwiftUI

struct CelebrationEvent: Identifiable, Equatable {
    let id = UUID()
    let startedAt = Date()
    let headline: String
    let subtitle: String
}

private struct ConfettiParticle {
    enum ShapeKind {
        case ribbon
        case circle
        case star
        case diamond
    }

    let originXFraction: Double   // 0...1 relative to canvas width
    let originYFraction: Double   // 0...1 relative to canvas height
    let vx: Double                // initial horizontal velocity (pt/s)
    let vy: Double                // initial vertical velocity (pt/s, negative = up)
    let gravity: Double           // downward acceleration (pt/s^2)
    let drag: Double              // velocity damping factor
    let wobbleFreq: Double        // flutter frequency
    let wobbleAmp: Double         // horizontal sway amplitude
    let rotationSpeed: Double
    let initialRotation: Double
    let flipSpeed: Double         // 3D tumble speed
    let flipPhase: Double
    let width: Double
    let height: Double
    let color: Color
    let shape: ShapeKind
    let delay: Double             // slight stagger for richer burst
}

struct CelebrationOverlayView: View {
    let event: CelebrationEvent
    var isCompact: Bool = false

    @State private var particles: [ConfettiParticle] = []
    @State private var badgeVisible: Bool = false

    private let totalDuration: TimeInterval = 2.9

    var body: some View {
        ZStack {
            // 1. Physics-driven Confetti & Firework Sparkles (GPU Canvas)
            TimelineView(.animation(minimumInterval: 1.0 / 60.0)) { timeline in
                let elapsed = timeline.date.timeIntervalSince(event.startedAt)
                Canvas { context, size in
                    guard elapsed >= 0, elapsed <= totalDuration else { return }

                    // Subtle expanding firework glow rings at burst start
                    if elapsed < 0.75 {
                        let ringT = elapsed / 0.75
                        let eased = 1.0 - pow(1.0 - ringT, 3)
                        let alpha = (1.0 - ringT) * 0.28
                        let maxR = min(size.width, size.height) * (isCompact ? 0.55 : 0.34)
                        let r = maxR * eased
                        let center = CGPoint(x: size.width * 0.5, y: size.height * (isCompact ? 0.5 : 0.34))
                        let ringRect = CGRect(x: center.x - r, y: center.y - r, width: r * 2, height: r * 2)
                        context.stroke(
                            Path(ellipseIn: ringRect),
                            with: .color(Color(red: 1.0, green: 0.78, blue: 0.30).opacity(alpha)),
                            lineWidth: max(1, (1.0 - ringT) * 3.0)
                        )
                    }

                    // Draw confetti particles
                    for p in particles {
                        let t = elapsed - p.delay
                        guard t > 0 else { continue }

                        let life = totalDuration - p.delay
                        let progress = min(1.0, t / max(0.2, life))

                        // Exponential air drag integration
                        let damping = (1.0 - exp(-p.drag * t)) / p.drag
                        let x = size.width * p.originXFraction
                            + p.vx * damping
                            + sin(t * p.wobbleFreq + p.flipPhase) * p.wobbleAmp * min(1.0, t * 1.4)
                        let y = size.height * p.originYFraction
                            + p.vy * damping
                            + 0.5 * p.gravity * t * t

                        // Smooth fade out near the end
                        let fadeIn = min(1.0, t * 14.0)
                        let fadeOut = progress > 0.62 ? max(0.0, 1.0 - (progress - 0.62) / 0.38) : 1.0
                        let opacity = fadeIn * fadeOut
                        guard opacity > 0.01 else { continue }

                        let angle = p.initialRotation + p.rotationSpeed * t
                        let flipScale = 0.28 + 0.72 * abs(cos(t * p.flipSpeed + p.flipPhase))

                        var particleCtx = context
                        particleCtx.opacity = opacity
                        particleCtx.translateBy(x: x, y: y)
                        particleCtx.rotate(by: .radians(angle))
                        particleCtx.scaleBy(x: flipScale, y: 1.0)

                        let rect = CGRect(x: -p.width / 2, y: -p.height / 2, width: p.width, height: p.height)

                        switch p.shape {
                        case .ribbon:
                            let path = Path(roundedRect: rect, cornerRadius: min(p.width, p.height) * 0.35)
                            particleCtx.fill(path, with: .color(p.color))
                        case .circle:
                            let d = min(p.width, p.height)
                            let cRect = CGRect(x: -d / 2, y: -d / 2, width: d, height: d)
                            particleCtx.fill(Path(ellipseIn: cRect), with: .color(p.color))
                        case .diamond:
                            var path = Path()
                            let hw = p.width * 0.5
                            let hh = p.height * 0.5
                            path.move(to: CGPoint(x: 0, y: -hh))
                            path.addLine(to: CGPoint(x: hw, y: 0))
                            path.addLine(to: CGPoint(x: 0, y: hh))
                            path.addLine(to: CGPoint(x: -hw, y: 0))
                            path.closeSubpath()
                            particleCtx.fill(path, with: .color(p.color))
                        case .star:
                            let path = fourPointStarPath(radius: max(p.width, p.height) * 0.6)
                            particleCtx.fill(path, with: .color(p.color))
                        }
                    }
                }
            }

            // 2. Refined Frosted-Glass "你真棒！" Celebration Badge
            VStack {
                if !isCompact {
                    Spacer().frame(height: 68)
                }

                if badgeVisible {
                    celebrationBadge
                        .transition(
                            .asymmetric(
                                insertion: .scale(scale: 0.72).combined(with: .opacity),
                                removal: .scale(scale: 0.94).combined(with: .opacity)
                            )
                        )
                }

                if !isCompact {
                    Spacer()
                }
            }
        }
        .allowsHitTesting(false)
        .onAppear {
            particles = Self.generateParticles(isCompact: isCompact)
            withAnimation(.spring(response: 0.42, dampingFraction: 0.68)) {
                badgeVisible = true
            }
            DispatchQueue.main.asyncAfter(deadline: .now() + 2.25) {
                withAnimation(.easeOut(duration: 0.45)) {
                    badgeVisible = false
                }
            }
        }
    }

    private var celebrationBadge: some View {
        Group {
            if isCompact {
                HStack(spacing: 6) {
                    Image(systemName: "sparkles")
                        .font(.system(size: 13, weight: .semibold))
                        .foregroundStyle(
                            LinearGradient(
                                colors: [Color(red: 1.0, green: 0.68, blue: 0.18), Color(red: 0.98, green: 0.36, blue: 0.54)],
                                startPoint: .topLeading,
                                endPoint: .bottomTrailing
                            )
                        )
                    Text(event.headline)
                        .font(.system(size: 14, weight: .bold, design: .rounded))
                        .foregroundStyle(.primary)
                }
                .padding(.horizontal, 14)
                .padding(.vertical, 7)
                .background(.ultraThinMaterial, in: Capsule())
                .overlay(
                    Capsule()
                        .strokeBorder(
                            LinearGradient(
                                colors: [
                                    Color(red: 1.0, green: 0.76, blue: 0.28).opacity(0.65),
                                    Color(red: 0.98, green: 0.44, blue: 0.62).opacity(0.55)
                                ],
                                startPoint: .topLeading,
                                endPoint: .bottomTrailing
                            ),
                            lineWidth: 1.2
                        )
                )
                .shadow(color: .black.opacity(0.14), radius: 10, y: 4)
            } else {
                HStack(spacing: 12) {
                    ZStack {
                        Circle()
                            .fill(
                                LinearGradient(
                                    colors: [
                                        Color(red: 1.0, green: 0.76, blue: 0.26).opacity(0.24),
                                        Color(red: 0.98, green: 0.40, blue: 0.58).opacity(0.20)
                                    ],
                                    startPoint: .topLeading,
                                    endPoint: .bottomTrailing
                                )
                            )
                            .frame(width: 38, height: 38)

                        Image(systemName: "sparkles")
                            .font(.system(size: 18, weight: .semibold))
                            .foregroundStyle(
                                LinearGradient(
                                    colors: [Color(red: 0.98, green: 0.64, blue: 0.12), Color(red: 0.95, green: 0.32, blue: 0.52)],
                                    startPoint: .topLeading,
                                    endPoint: .bottomTrailing
                                )
                            )
                    }

                    VStack(alignment: .leading, spacing: 2) {
                        Text(event.headline)
                            .font(.system(size: 19, weight: .bold, design: .rounded))
                            .foregroundStyle(
                                LinearGradient(
                                    colors: [Color.primary, Color.primary.opacity(0.82)],
                                    startPoint: .leading,
                                    endPoint: .trailing
                                )
                            )
                        if !event.subtitle.isEmpty {
                            Text(event.subtitle)
                                .font(.system(size: 12))
                                .foregroundStyle(.secondary)
                        }
                    }
                }
                .padding(.horizontal, 20)
                .padding(.vertical, 12)
                .background(.ultraThinMaterial, in: Capsule())
                .overlay(
                    Capsule()
                        .strokeBorder(
                            LinearGradient(
                                colors: [
                                    Color(red: 1.0, green: 0.78, blue: 0.30).opacity(0.70),
                                    Color(red: 0.98, green: 0.44, blue: 0.62).opacity(0.55),
                                    Color(red: 0.38, green: 0.66, blue: 1.0).opacity(0.55)
                                ],
                                startPoint: .topLeading,
                                endPoint: .bottomTrailing
                            ),
                            lineWidth: 1.25
                        )
                )
                .shadow(color: Color.black.opacity(0.12), radius: 18, y: 8)
            }
        }
    }

    private func fourPointStarPath(radius: Double) -> Path {
        var path = Path()
        let inner = radius * 0.32
        for i in 0..<8 {
            let angle = Double(i) * .pi / 4.0
            let r = (i % 2 == 0) ? radius : inner
            let pt = CGPoint(x: cos(angle) * r, y: sin(angle) * r)
            if i == 0 { path.move(to: pt) } else { path.addLine(to: pt) }
        }
        path.closeSubpath()
        return path
    }

    private static func generateParticles(isCompact: Bool) -> [ConfettiParticle] {
        let palette: [Color] = [
            Color(red: 1.00, green: 0.42, blue: 0.48), // coral rose
            Color(red: 1.00, green: 0.76, blue: 0.24), // warm gold
            Color(red: 0.26, green: 0.76, blue: 0.62), // fresh mint
            Color(red: 0.32, green: 0.60, blue: 1.00), // sky blue
            Color(red: 0.72, green: 0.48, blue: 0.98), // soft lavender
            Color(red: 1.00, green: 0.58, blue: 0.28)  // peach orange
        ]
        let shapes: [ConfettiParticle.ShapeKind] = [.ribbon, .ribbon, .circle, .star, .diamond]

        var result: [ConfettiParticle] = []
        let count = isCompact ? 34 : 96

        for i in 0..<count {
            let group = i % 3
            let originX: Double
            let originY: Double
            let angle: Double
            let speed: Double
            let delay: Double

            if isCompact {
                originX = 0.5
                originY = 0.55
                angle = Double.random(in: -Double.pi...0)
                speed = Double.random(in: 95...240)
                delay = Double.random(in: 0...0.08)
            } else if group == 0 {
                // Center upper-mid firework bloom
                originX = 0.5 + Double.random(in: -0.04...0.04)
                originY = 0.34 + Double.random(in: -0.03...0.03)
                angle = Double.random(in: 0...(2 * .pi))
                speed = Double.random(in: 180...470)
                delay = Double.random(in: 0...0.07)
            } else if group == 1 {
                // Left celebratory cannon
                originX = 0.14
                originY = 0.78
                angle = Double.random(in: (-0.42 * .pi)...(-0.16 * .pi))
                speed = Double.random(in: 380...690)
                delay = Double.random(in: 0.05...0.16)
            } else {
                // Right celebratory cannon
                originX = 0.86
                originY = 0.78
                angle = Double.random(in: (-0.84 * .pi)...(-0.58 * .pi))
                speed = Double.random(in: 380...690)
                delay = Double.random(in: 0.05...0.16)
            }

            let shape = shapes[Int.random(in: 0..<shapes.count)]
            let baseSize = isCompact ? Double.random(in: 4.5...7.5) : Double.random(in: 6.5...11.5)
            let w = shape == .ribbon ? baseSize * 1.45 : baseSize
            let h = shape == .ribbon ? baseSize * 0.62 : baseSize

            result.append(
                ConfettiParticle(
                    originXFraction: originX,
                    originYFraction: originY,
                    vx: cos(angle) * speed,
                    vy: sin(angle) * speed,
                    gravity: isCompact ? Double.random(in: 220...340) : Double.random(in: 280...430),
                    drag: Double.random(in: 1.35...2.15),
                    wobbleFreq: Double.random(in: 4.0...8.5),
                    wobbleAmp: isCompact ? Double.random(in: 6...14) : Double.random(in: 14...32),
                    rotationSpeed: Double.random(in: -6.5...6.5),
                    initialRotation: Double.random(in: 0...(2 * .pi)),
                    flipSpeed: Double.random(in: 5.5...11.0),
                    flipPhase: Double.random(in: 0...(2 * .pi)),
                    width: w,
                    height: h,
                    color: palette[Int.random(in: 0..<palette.count)],
                    shape: shape,
                    delay: delay
                )
            )
        }
        return result
    }
}
