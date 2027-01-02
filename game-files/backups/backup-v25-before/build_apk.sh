#!/bin/bash
set -e
export JAVA_HOME=$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK
export PATH=$JAVA_HOME/bin:$PATH
SDK=$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Data/PlaybackEngines/AndroidPlayer/SDK
BT=$SDK/build-tools/36.0.0
AJAR=$SDK/platforms/android-34/android.jar
PRJ=$HOME/workspace/football-career/repo/unity/FootballCareerUnity/Library/Bee/Android/Prj/IL2CPP/Gradle
WORK=$HOME/workspace/football-career/manual-apk/work
rm -rf $WORK; mkdir -p $WORK/{aar,res,classes,dex}
# extract AARs
for a in ~/workspace/football-career/manual-apk/deps-resolved/*.aar $PRJ/unityLibrary/libs/common.aar; do
  n=$(basename $a .aar); mkdir -p $WORK/aar/$n; cd $WORK/aar/$n; unzip -oq $a; cd - >/dev/null
done
# launcher icon from official logo (Mohammed request)
cp -r $PRJ/launcher/src/main/res $WORK/launcher-res
python3 - <<'PYEOF'
from PIL import Image
import os
logo=Image.open(os.path.expanduser('~/workspace/football-career/repo/docs/assets/football_empir_logo.jpg')).convert('RGB')
work=os.path.expanduser('~/workspace/football-career/manual-apk/work/launcher-res')
for d,icon,fg in [('mdpi',48,108),('hdpi',72,162),('xhdpi',96,216),('xxhdpi',144,324),('xxxhdpi',192,432)]:
    os.makedirs(f'{work}/mipmap-{d}',exist_ok=True)
    logo.resize((icon,icon),Image.LANCZOS).save(f'{work}/mipmap-{d}/app_icon.png')
    logo.resize((fg,fg),Image.LANCZOS).save(f'{work}/mipmap-{d}/ic_launcher_foreground.png')
    Image.new('RGB',(fg,fg),(10,10,20)).save(f'{work}/mipmap-{d}/ic_launcher_background.png')
print('ICON_OK')
PYEOF
# compile resources: launcher, unityLibrary, all aar res
i=0
for r in $WORK/launcher-res $PRJ/unityLibrary/src/main/res $WORK/aar/*/res; do
  [ -d "$r" ] || continue
  $BT/aapt2 compile --dir $r -o $WORK/res/$i.zip 2>>$WORK/aapt2-compile.log || echo "res fail $r"
  i=$((i+1))
done
ls $WORK/res/*.zip | wc -l
# merged manifest
cat > $WORK/AndroidManifest.xml <<'XML'
<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="com.footballempire.career" android:versionCode="15" android:versionName="2.4" android:installLocation="preferExternal">
  <uses-sdk android:minSdkVersion="24" android:targetSdkVersion="34"/>
  <uses-permission android:name="com.android.vending.BILLING"/>
  <queries><intent><action android:name="com.android.vending.billing.InAppBillingService.BIND"/></intent><intent><action android:name="com.google.android.apps.play.billingtestcompanion.BillingOverrideService.BIND"/></intent></queries>
  <uses-feature android:glEsVersion="0x00030000"/>
  <uses-feature android:name="android.hardware.vulkan.version" android:required="false"/>
  <uses-feature android:name="android.hardware.touchscreen" android:required="false"/>
  <uses-feature android:name="android.hardware.touchscreen.multitouch" android:required="false"/>
  <uses-feature android:name="android.hardware.touchscreen.multitouch.distinct" android:required="false"/>
  <supports-screens android:smallScreens="true" android:normalScreens="true" android:largeScreens="true" android:xlargeScreens="true" android:anyDensity="true"/>
  <application android:icon="@mipmap/app_icon" android:label="@string/app_name" android:appCategory="game" android:enableOnBackInvokedCallback="true" android:extractNativeLibs="true">
    <meta-data android:name="unity.splash-mode" android:value="0"/>
    <meta-data android:name="unity.splash-enable" android:value="True"/>
    <meta-data android:name="unity.launch-fullscreen" android:value="True"/>
    <meta-data android:name="unity.render-outside-safearea" android:value="True"/>
    <meta-data android:name="notch.config" android:value="portrait|landscape"/>
    <meta-data android:name="unity.auto-report-fully-drawn" android:value="true"/>
    <meta-data android:name="unity.strip-engine-code" android:value="true"/>
    <meta-data android:name="unity.run-without-focus" android:value="false"/>
    <meta-data android:name="unity.auto-set-game-state" android:value="true"/>
    <activity android:configChanges="mcc|mnc|locale|touchscreen|keyboard|keyboardHidden|navigation|orientation|screenLayout|uiMode|screenSize|smallestScreenSize|fontScale|layoutDirection|density" android:enabled="true" android:exported="true" android:hardwareAccelerated="false" android:launchMode="singleTask" android:name="com.unity3d.player.UnityPlayerGameActivity" android:resizeableActivity="true" android:screenOrientation="landscape" android:theme="@style/BaseUnityGameActivityTheme">
      <intent-filter>
        <category android:name="android.intent.category.LAUNCHER"/>
        <action android:name="android.intent.action.MAIN"/>
      </intent-filter>
      <meta-data android:name="unityplayer.UnityActivity" android:value="true"/>
      <meta-data android:name="android.app.lib_name" android:value="game"/>
      <meta-data android:name="WindowManagerPreference:FreeformWindowSize" android:value="@string/FreeformWindowSize_maximize"/>
      <meta-data android:name="WindowManagerPreference:FreeformWindowOrientation" android:value="@string/FreeformWindowOrientation_landscape"/>
      <meta-data android:name="notch_support" android:value="true"/>
    </activity>
    <meta-data android:name="com.google.android.play.billingclient.version" android:value="8.3.0"/>
    <activity android:name="com.android.billingclient.api.ProxyBillingActivity" android:configChanges="keyboard|keyboardHidden|screenLayout|screenSize|orientation" android:exported="false" android:theme="@android:style/Theme.Translucent.NoTitleBar"/>
    <activity android:name="com.android.billingclient.api.ProxyBillingActivityV2" android:configChanges="keyboard|keyboardHidden|screenLayout|screenSize|orientation" android:exported="false" android:theme="@android:style/Theme.Translucent.NoTitleBar"/>
    <activity android:name="com.google.android.gms.common.api.GoogleApiActivity" android:theme="@android:style/Theme.Translucent.NoTitleBar" android:exported="false"/>
    <provider android:name="androidx.startup.InitializationProvider" android:authorities="com.footballempire.career.androidx-startup" android:exported="false">
      <meta-data android:name="androidx.emoji2.text.EmojiCompatInitializer" android:value="androidx.startup"/>
      <meta-data android:name="androidx.lifecycle.ProcessLifecycleInitializer" android:value="androidx.startup"/>
      <meta-data android:name="androidx.profileinstaller.ProfileInstallerInitializer" android:value="androidx.startup"/>
    </provider>
    <receiver android:name="androidx.profileinstaller.ProfileInstallReceiver" android:directBootAware="false" android:enabled="true" android:exported="true" android:permission="android.permission.DUMP"><intent-filter><action android:name="androidx.profileinstaller.action.INSTALL_PROFILE"/></intent-filter><intent-filter><action android:name="androidx.profileinstaller.action.SKIP_FILE"/></intent-filter><intent-filter><action android:name="androidx.profileinstaller.action.SAVE_PROFILE"/></intent-filter><intent-filter><action android:name="androidx.profileinstaller.action.BENCHMARK_OPERATION"/></intent-filter></receiver>
    <service android:name="com.google.android.datatransport.runtime.scheduling.jobscheduling.JobInfoSchedulerService" android:exported="false" android:permission="android.permission.BIND_JOB_SERVICE"/>
    <receiver android:name="com.google.android.datatransport.runtime.scheduling.jobscheduling.AlarmManagerSchedulerBroadcastReceiver" android:exported="false"/>
    <service android:name="com.google.android.datatransport.runtime.backends.TransportBackendDiscovery" android:exported="false">
      <meta-data android:name="backend:com.google.android.datatransport.cct.CctBackendFactory" android:value="cct"/>
    </service>
  </application>
</manifest>
XML
EXTRA_PKGS=$(grep -ho 'package="[^"]*"' $WORK/aar/*/AndroidManifest.xml | sed 's/package="//;s/"//' | sort -u | paste -sd: -)
EXTRA_PKGS="com.unity3d.player:$EXTRA_PKGS"
echo "extra-packages: $EXTRA_PKGS"
$BT/aapt2 link -o $WORK/base.apk --extra-packages "$EXTRA_PKGS" -I $AJAR --manifest $WORK/AndroidManifest.xml --java $WORK/gen --min-sdk-version 24 --target-sdk-version 34 --version-code 15 --version-name 2.4 $WORK/res/*.zip 2>$WORK/aapt2-link.log || { tail -30 $WORK/aapt2-link.log; exit 1; }
echo LINK_OK; ls -lh $WORK/base.apk
# compile java: R.java + UnityPlayerGameActivity
CP=$AJAR:$PRJ/unityLibrary/libs/unity-classes.jar:$(ls ~/workspace/football-career/manual-apk/deps-resolved/*.jar | tr '\n' ':')$(find $WORK/aar \( -name classes.jar -o -path '*/libs/*.jar' \) | tr '\n' ':')
find $WORK/gen -name "*.java" > $WORK/sources.txt
echo $PRJ/unityLibrary/src/main/java/com/unity3d/player/UnityPlayerGameActivity.java >> $WORK/sources.txt
javac -encoding UTF-8 -source 17 -target 17 -cp $CP -d $WORK/classes @$WORK/sources.txt 2>$WORK/javac.log || { tail -30 $WORK/javac.log; exit 1; }
echo JAVAC_OK
# dex all jars + classes
cd $WORK/classes && jar cf $WORK/app-classes.jar . && cd - >/dev/null
$BT/d8 --release --min-api 24 --lib $AJAR --output $WORK/dex $WORK/app-classes.jar $PRJ/unityLibrary/libs/unity-classes.jar ~/workspace/football-career/manual-apk/deps-resolved/*.jar $(find $WORK/aar \( -name classes.jar -o -path '*/libs/*.jar' \)) 2>$WORK/d8.log || { tail -30 $WORK/d8.log; exit 1; }
echo D8_OK; ls -lh $WORK/dex
# package final APK
mkdir -p $HOME/workspace/football-career/build
cp $WORK/base.apk $WORK/unsigned.apk
cd $WORK/dex && zip -q $WORK/unsigned.apk classes*.dex && cd - >/dev/null
# assets + jniLibs from unityLibrary and aars
cd $PRJ/unityLibrary/src/main && zip -qr $WORK/unsigned.apk assets -x '*.resource' '*.obb' '*.bundle' '*.unity3d' '*.ress' '*.unityexp' && find assets -type f \( -name '*.resource' -o -name '*.obb' -o -name '*.bundle' -o -name '*.unity3d' -o -name '*.ress' -o -name '*.unityexp' \) -print0 | xargs -0 -r zip -q0 $WORK/unsigned.apk && cd - >/dev/null
mkdir -p $WORK/libstage/lib
cp -r $PRJ/unityLibrary/src/main/jniLibs/* $WORK/libstage/lib/ 2>/dev/null || true
for j in $WORK/aar/*/jni/*; do [ -d "$j" ] && cp -rn $j $WORK/libstage/lib/ 2>/dev/null || true; done
# IL2CPP: keep arm64-v8a + armeabi-v7a only
find $WORK/libstage/lib -mindepth 1 -maxdepth 1 ! -name armeabi-v7a ! -name arm64-v8a -exec rm -rf {} +
ls $WORK/libstage/lib/
# strip debug symbols (Debug IL2CPP libs are >100MB each unstripped)
STRIP=$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Data/PlaybackEngines/AndroidPlayer/NDK/toolchains/llvm/prebuilt/linux-x86_64/bin/llvm-strip
find $WORK/libstage/lib -name '*.so' -exec $STRIP --strip-all {} +
# libgame.so + libswappywrapper.so: built by CMake externalNativeBuild in Gradle; manual build must compile them
NDK=$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Data/PlaybackEngines/AndroidPlayer/NDK
TC=$NDK/toolchains/llvm/prebuilt/linux-x86_64/bin
GA=$WORK/aar/games-activity-4.4.2/prefab/modules
SW=$WORK/aar/games-frame-pacing-1.10.0/prefab/modules
for spec in "arm64-v8a aarch64-linux-android24 aarch64-linux-android" "armeabi-v7a armv7a-linux-androideabi24 arm-linux-androideabi"; do
  set -- $spec; ABI=$1; TRIPLE=$2; SYS=$3
  $TC/$TRIPLE-clang++ -shared -O2 -fPIC -DEXTERNAL_GAME_ACTIVITY_CODE -I$PRJ/unityLibrary/src/main/cpp/GameActivity -I$GA/game-activity/include $PRJ/unityLibrary/src/main/cpp/GameActivity/*.cpp $GA/game-activity_static/libs/android.$ABI/libgame-activity_static.a -landroid -llog -lc++_shared -o $WORK/libstage/lib/$ABI/libgame.so
  $TC/$TRIPLE-clang++ -shared -O2 -fPIC -DEXTERNAL_FRAME_PACING_CODE -Wl,--wrap=__android_log_print -I$PRJ/unityLibrary/src/main/cpp/FramePacing -I$SW/swappy/include $PRJ/unityLibrary/src/main/cpp/FramePacing/*.cpp $SW/swappy_static/libs/android.${ABI}_API24_NDK23_cpp_shared_Release/libswappy.a -landroid -llog -lc++_shared -o $WORK/libstage/lib/$ABI/libswappywrapper.so
  cp $NDK/toolchains/llvm/prebuilt/linux-x86_64/sysroot/usr/lib/$SYS/libc++_shared.so $WORK/libstage/lib/$ABI/
done
find $WORK/libstage/lib -name '*.so' -exec $STRIP --strip-all {} +
ls $WORK/libstage/lib/*/
# stored (uncompressed) so zipalign -p page-aligns native libs
cd $WORK/libstage && zip -qr0 $WORK/unsigned.apk lib && cd - >/dev/null
ls $WORK/libstage/lib/*/ 
$BT/zipalign -f -p 4 $WORK/unsigned.apk $WORK/aligned.apk
if [ ! -f $HOME/workspace/football-career/manual-apk/debug.keystore ]; then
  keytool -genkeypair -keystore $HOME/workspace/football-career/manual-apk/debug.keystore -storepass android -keypass android -alias androiddebugkey -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Android Debug,O=Android,C=US" >/dev/null 2>&1
fi
$BT/apksigner sign --ks $HOME/workspace/football-career/manual-apk/debug.keystore --ks-pass pass:android --key-pass pass:android --out $HOME/workspace/football-career/build/FootballEmpire.apk $WORK/aligned.apk
$BT/apksigner verify --verbose $HOME/workspace/football-career/build/FootballEmpire.apk | head -5
ls -lh $HOME/workspace/football-career/build/FootballEmpire.apk
echo APK_OK
