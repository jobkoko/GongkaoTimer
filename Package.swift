// swift-tools-version: 5.10
import PackageDescription

let package = Package(
    name: "GongkaoTimer",
    platforms: [
        .macOS(.v14)
    ],
    products: [
        .executable(name: "GongkaoTimer", targets: ["GongkaoTimer"])
    ],
    targets: [
        .executableTarget(
            name: "GongkaoTimer",
            path: "Sources/GongkaoTimer"
        )
    ]
)
