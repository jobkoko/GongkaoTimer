import AppKit
import Foundation

// Programmatically renders a clean macOS squircle stopwatch icon for GongkaoTimer
let outputDir = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "AppIcon.iconset"
let fm = FileManager.default
try? fm.removeItem(atPath: outputDir)
try fm.createDirectory(atPath: outputDir, withIntermediateDirectories: true)

func renderIcon(size: Int) -> Data? {
    let rep = NSBitmapImageRep(
        bitmapDataPlanes: nil,
        pixelsWide: size,
        pixelsHigh: size,
        bitsPerSample: 8,
        samplesPerPixel: 4,
        hasAlpha: true,
        isPlanar: false,
        colorSpaceName: .deviceRGB,
        bytesPerRow: 0,
        bitsPerPixel: 0
    )!
    rep.size = NSSize(width: size, height: size)

    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    guard let ctx = NSGraphicsContext.current?.cgContext else { return nil }

    let s = CGFloat(size)
    let pad = s * 0.08
    let rect = CGRect(x: pad, y: pad, width: s - pad * 2, height: s - pad * 2)
    let corner = rect.width * 0.225

    // Background rounded square with blue gradient
    let bgPath = CGPath(roundedRect: rect, cornerWidth: corner, cornerHeight: corner, transform: nil)
    ctx.saveGState()
    ctx.addPath(bgPath)
    ctx.clip()

    let colors = [
        NSColor(calibratedRed: 0.12, green: 0.36, blue: 0.86, alpha: 1.0).cgColor,
        NSColor(calibratedRed: 0.24, green: 0.62, blue: 0.96, alpha: 1.0).cgColor
    ] as CFArray
    let grad = CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(), colors: colors, locations: [0.0, 1.0])!
    ctx.drawLinearGradient(grad, start: CGPoint(x: rect.minX, y: rect.minY), end: CGPoint(x: rect.maxX, y: rect.maxY), options: [])
    ctx.restoreGState()

    // Subtle inner highlight border
    ctx.saveGState()
    ctx.addPath(bgPath)
    ctx.setStrokeColor(NSColor.white.withAlphaComponent(0.22).cgColor)
    ctx.setLineWidth(max(1, s * 0.014))
    ctx.strokePath()
    ctx.restoreGState()

    // Stopwatch body ring
    let cx = s * 0.5
    let cy = s * 0.465
    let radius = s * 0.27

    // Top crown button
    ctx.saveGState()
    ctx.setFillColor(NSColor.white.cgColor)
    let crownW = s * 0.13
    let crownH = s * 0.048
    let crownRect = CGRect(x: cx - crownW / 2, y: cy + radius + s * 0.055, width: crownW, height: crownH)
    let crownPath = CGPath(roundedRect: crownRect, cornerWidth: crownH * 0.45, cornerHeight: crownH * 0.45, transform: nil)
    ctx.addPath(crownPath)
    ctx.fillPath()

    // Crown stem
    let stemW = s * 0.045
    let stemRect = CGRect(x: cx - stemW / 2, y: cy + radius + s * 0.015, width: stemW, height: s * 0.045)
    ctx.fill(stemRect)
    ctx.restoreGState()

    // Outer white ring
    ctx.saveGState()
    ctx.setStrokeColor(NSColor.white.cgColor)
    ctx.setLineWidth(max(2, s * 0.058))
    ctx.addArc(center: CGPoint(x: cx, y: cy), radius: radius, startAngle: 0, endAngle: .pi * 2, clockwise: false)
    ctx.strokePath()
    ctx.restoreGState()

    // Inner accent arc (progress)
    ctx.saveGState()
    ctx.setStrokeColor(NSColor(calibratedRed: 0.99, green: 0.80, blue: 0.25, alpha: 1.0).cgColor)
    ctx.setLineWidth(max(1.5, s * 0.042))
    ctx.setLineCap(.round)
    ctx.addArc(center: CGPoint(x: cx, y: cy), radius: radius * 0.72, startAngle: .pi / 2, endAngle: -.pi * 0.15, clockwise: true)
    ctx.strokePath()
    ctx.restoreGState()

    // Clock hand pointing up-right
    ctx.saveGState()
    ctx.setStrokeColor(NSColor.white.cgColor)
    ctx.setLineWidth(max(1.5, s * 0.045))
    ctx.setLineCap(.round)
    ctx.move(to: CGPoint(x: cx, y: cy))
    ctx.addLine(to: CGPoint(x: cx + radius * 0.44, y: cy + radius * 0.42))
    ctx.strokePath()

    // Center dot
    ctx.setFillColor(NSColor.white.cgColor)
    let dotR = s * 0.042
    ctx.fillEllipse(in: CGRect(x: cx - dotR, y: cy - dotR, width: dotR * 2, height: dotR * 2))
    ctx.restoreGState()

    NSGraphicsContext.restoreGraphicsState()
    return rep.representation(using: .png, properties: [:])
}

let specs: [(String, Int)] = [
    ("icon_16x16.png", 16),
    ("icon_16x16@2x.png", 32),
    ("icon_32x32.png", 32),
    ("icon_32x32@2x.png", 64),
    ("icon_128x128.png", 128),
    ("icon_128x128@2x.png", 256),
    ("icon_256x256.png", 256),
    ("icon_256x256@2x.png", 512),
    ("icon_512x512.png", 512),
    ("icon_512x512@2x.png", 1024)
]

for (filename, px) in specs {
    if let data = renderIcon(size: px) {
        try data.write(to: URL(fileURLWithPath: "\(outputDir)/\(filename)"))
    }
}
print("Generated iconset at \(outputDir)")
