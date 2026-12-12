$ErrorActionPreference='Stop'
$env:JAVA_HOME='C:\Program Files\Android\Android Studio\jbr'
$env:PATH="$env:JAVA_HOME\bin;$env:PATH"
$Sdk="$env:LOCALAPPDATA\Android\Sdk"
$Bt="$Sdk\build-tools\36.0.0"
$Java='C:\Program Files\Android\Android Studio\jbr\bin\java.exe'
$Javac='C:\Program Files\Android\Android Studio\jbr\bin\javac.exe'
$Keytool='C:\Program Files\Android\Android Studio\jbr\bin\keytool.exe'
$Jar=(Get-ChildItem "$Sdk\platforms\android-37.0\android.jar").FullName
$Root='C:\MuseTest\voicebridge-android'
Set-Location $Root
Remove-Item -Recurse -Force build -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force build\classes,build\dex | Out-Null
& "$Bt\aapt2.exe" link -o build\base.apk -I $Jar --manifest AndroidManifest.xml --min-sdk-version 26 --target-sdk-version 35
if($LASTEXITCODE -ne 0){throw 'aapt2 failed'}
& $Javac -source 8 -target 8 -bootclasspath $Jar -d build\classes src\com\softova\voicebridge\Ws.java src\com\softova\voicebridge\MainActivity.java
if($LASTEXITCODE -ne 0){throw 'javac failed'}
& "$Bt\d8.bat" --lib $Jar --min-api 26 --output build\dex (Get-ChildItem -Recurse build\classes -Filter *.class | % FullName)
if($LASTEXITCODE -ne 0){throw 'd8 failed'}
Copy-Item build\base.apk build\unsigned.apk
& $Java -cp "$Bt\lib\apksigner.jar" com.android.apksigner.ApkSignerTool sign --help | Out-Null
# add dex via zip
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[System.IO.Compression.ZipFile]::Open("$Root\build\unsigned.apk",'Update')
[System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$Root\build\dex\classes.dex",'classes.dex') | Out-Null
$zip.Dispose()
& "$Bt\zipalign.exe" -f 4 build\unsigned.apk build\aligned.apk
if(!(Test-Path debug.keystore)){
  & $Keytool -genkeypair -keystore debug.keystore -storepass android -keypass android -alias debug -keyalg RSA -keysize 2048 -validity 10000 -dname 'CN=VoiceBridge,O=softova,C=IT'
}
& "$Bt\apksigner.bat" sign --ks debug.keystore --ks-pass pass:android --key-pass pass:android --out VoiceBridge.apk build\aligned.apk
if($LASTEXITCODE -ne 0){throw 'sign failed'}
& "$Bt\apksigner.bat" verify VoiceBridge.apk
Get-Item VoiceBridge.apk | Select-Object Name,Length
