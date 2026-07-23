# Đóng gói

## Windows

Chạy `powershell -ExecutionPolicy Bypass -File scripts/build-windows.ps1`. Output self-contained `win-x64` và ZIP nằm trong `artifacts/windows`. `PublishTrimmed=false`. Có thể dùng Inno Setup để tạo installer từ thư mục publish; installer nên cài vào Program Files, dữ liệu người dùng vẫn ở LocalApplicationData.

## macOS

Chạy `./scripts/build-macos.sh` trên macOS. Script publish riêng `osx-arm64` và `osx-x64`, tạo `.app`, `Info.plist` và ZIP trong `artifacts/macos`.

Tạo DMG: `hdiutil create -volname EcommerceAnalytics -srcfolder EcommerceAnalytics.app -ov -format UDZO EcommerceAnalytics.dmg`.

Phát hành bên ngoài cần Apple Developer certificate và máy macOS:

```text
codesign --deep --force --options runtime --sign "Developer ID Application: ..." EcommerceAnalytics.app
xcrun notarytool submit EcommerceAnalytics.dmg --keychain-profile PROFILE --wait
xcrun stapler staple EcommerceAnalytics.dmg
```

Không lưu certificate, key hoặc profile trong repository.
