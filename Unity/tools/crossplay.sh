#!/usr/bin/env bash
# Runs only on a disposable Actions VM. The installed game needs neither Wine nor adb.
set -euo pipefail
mkdir -p evidence
export PATH="$ANDROID_HOME/cmdline-tools/latest/bin:$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$PATH"
export DISPLAY=:99 WINEARCH=win64 WINEDEBUG=-all WINEDLLOVERRIDES='mscoree,mshtml=d'
sudo setfacl -m "u:$USER:rw" /dev/kvm || sudo chmod 666 /dev/kvm
image='system-images;android-36;google_apis;x86_64'
sudo apt-get update -qq >apt.log && sudo apt-get install -y --no-install-recommends wine64 xvfb xauth libgl1-mesa-dri mesa-utils >>apt.log &
packages=$!
sdkmanager "emulator" "platform-tools" "$image" >sdk.log
export ANDROID_AVD_HOME="$RUNNER_TEMP/nl-devices"
mkdir -p "$ANDROID_AVD_HOME"
echo no | avdmanager create avd -f -n nl -k "$image" -d pixel_2 -p "$ANDROID_AVD_HOME/nl.avd"
test -s "$ANDROID_AVD_HOME/nl.avd/config.ini"
printf 'avd.ini.encoding=UTF-8\npath=%s/nl.avd\ntarget=android-36\n' "$ANDROID_AVD_HOME" >"$ANDROID_AVD_HOME/nl.ini"
emulator -list-avds | grep -Fx nl
wait "$packages"
export LIBGL_ALWAYS_SOFTWARE=1
Xvfb :99 -screen 0 1280x720x24 &
sleep 1
glxinfo -B
emulator -avd nl -no-window -no-audio -no-boot-anim -no-snapshot -gpu host -feature GLESDynamicVersion -memory 4096 -cores 2 >evidence/emulator.log 2>&1 &
function diagnostics() {
    cp player/host.log evidence/ 2>/dev/null || true
    grep "Graphics API Version" evidence/emulator.log || true
    tail -9 evidence/emulator.log
    tail -18 evidence/wine.log || true
    tail -15 evidence/host.log || true
    grep -Ei 'NLLINK|error|exception' evidence/host.log | tail -12 || true
    timeout 10 adb logcat -d >evidence/logcat.txt || true
    grep -E " E CRASH +: +#00| E CRASH +: signal| I Unity " evidence/logcat.txt | tail -8 || true
    grep -Ei 'NLHUD|NLLINK|NLMOBILE|Unity.*(error|exception)|AndroidRuntime.*FATAL|UnsatisfiedLink|Fatal signal' evidence/logcat.txt | tail -35 || true
    timeout 10 adb exec-out screencap -p > evidence/final.png || true
    tail -50 evidence/logcat.txt | grep -E "Unity|AndroidRuntime|DEBUG" | cut -c 1-180 || true
    adb emu kill || true
}
trap diagnostics EXIT
wine=/usr/lib/wine/wine64
"$wine" cmd /c ver
timeout 65 adb wait-for-device
for i in {1..120}; do
  if adb shell getprop sys.boot_completed | grep -q 1; then break; fi
  sleep 2
done
adb shell getprop ro.product.cpu.abilist
adb shell settings put secure immersive_mode_confirmations confirmed
adb shell wm size 720x1280
adb shell settings put system accelerometer_rotation 0
adb shell settings put system user_rotation 1
adb shell input keyevent 82
pkg=com.northline.wardog.v13
adb install -r apk/Northline-Android-arm64.apk
adb shell pm path "$pkg" | grep -F "package:"
adb shell dumpsys package "$pkg" > evidence/package.txt
grep -F "versionName=1.3" evidence/package.txt
adb reverse tcp:29739 tcp:29739
component=$(adb shell cmd package resolve-activity --brief "$pkg" | tail -1 | tr -d '\r')
adb logcat -c
function wait_log() {
  for ((i=0; i<$2; i++)); do
    if adb logcat -d -s CRASH AndroidRuntime | grep -E "Fatal signal|Forwarding signal|FATAL EXCEPTION" >/dev/null; then return 1; fi
    if adb logcat -d -s Unity | grep -F "$1" >/dev/null; then return 0; fi
    sleep 2
  done
  return 1
}
adb shell am start -n "$component" --es northlineTest hud
sleep 8
adb shell input tap 918 526
wait_log 'NLHUD deploy' 60
sleep 8
adb exec-out screencap -p > evidence/deployment.png
adb shell input tap 1100 650
wait_log 'NLHUD ready' 35
adb exec-out screencap -p > evidence/playing.png
adb shell input tap 1206 338
wait_log 'NLHUD aim' 15
sleep 2
adb shell input tap 1206 338
wait_log 'NLHUD feedback OK' 35
adb pull "/sdcard/Android/data/$pkg/files/combat.png" evidence/combat.png
if adb logcat -d -s Unity | grep -E 'Exception:|NLLINK failed'; then exit 1; fi
adb logcat -d -s Unity > evidence/handset.log
grep NLHUD evidence/handset.log
adb shell am force-stop "$pkg"
adb logcat -c
adb shell am start -n "$component" --es northlineTest roundhud
wait_log 'NLHUD shop' 65
adb exec-out screencap -p > evidence/shop.png
adb shell input tap 806 293
wait_log 'NLHUD test knife' 40
adb shell input tap 1220 670
wait_log 'NLHUD blade ready' 30
adb exec-out screencap -p > evidence/blade.png
adb shell input tap 1220 670
wait_log 'NLHUD draw pistol' 30
adb shell input tap 354 650
wait_log 'NLHUD dropped' 30
adb shell input tap 354 650
wait_log 'NLHUD device' 40
adb shell input swipe 981 440 981 440 3000
wait_log 'NLHUD round OK' 35
adb pull "/sdcard/Android/data/$pkg/files/round.png" evidence/round.png
adb logcat -d -s Unity > evidence/round.log
if grep -E 'Exception:|ERROR: Shader|Shader error' evidence/round.log; then exit 1; fi
adb shell am force-stop "$pkg"
adb logcat -c
# Start the timed connection after the emulator has warmed its shader cache.
(cd player && "$wine" '战犬：决战工附.exe' -batchmode -nographics -silent-crashes -logFile host.log -runInBackground -northline-hostcheck -northline-roundlink) >evidence/wine.log 2>&1 &
for i in {1..60}; do
  if grep -q 'NLLINK LISTEN' player/host.log 2>/dev/null; then break; fi
  sleep 1
done
adb shell am start -n "$component" --es northlineTest roundlink
wait_log 'NLMOBILE touch OK' 45
wait_log 'NLMOBILE HOME' 25
sleep 3
adb exec-out screencap -p > evidence/menu.png
adb shell input tap 861 51
sleep 3
adb shell input swipe 1220 670 845 290 950
sleep 2
adb shell input tap 405 44
sleep 2
adb exec-out screencap -p > evidence/layout.png
adb shell input tap 1197 45
sleep 2
adb shell input tap 230 515
sleep 4
adb shell input tap 933 339
sleep 3
adb exec-out screencap -p > evidence/story.png
adb shell input tap 210 440
wait_log 'NLMOBILE chapter 2' 20
sleep 5
wait_log 'NLLINK GUEST OK defusal' 1
adb logcat -d -s Unity > evidence/crossplay.log
grep -F 'NLLINK input Pickup' evidence/crossplay.log
grep 'NLLINK HOST OK' player/host.log
! adb logcat -d -s Unity | grep -E 'Exception:|NLLINK failed'

adb exec-out screencap -p > evidence/chapter.png

# Restart the actual app to check that the resized control was saved to disk.
adb shell am force-stop "$pkg"
adb logcat -c
adb shell am start -n "$component" --es northlineTest roundhud
wait_log 'NLHUD shop' 65
adb shell input tap 806 293
wait_log 'NLHUD test knife' 40
adb shell input tap 845 290
wait_log 'NLHUD blade ready' 30
adb exec-out screencap -p > evidence/rebound.png
adb logcat -d -s Unity > evidence/rebound.log
if grep -E 'Exception:|ERROR: Shader|Shader error' evidence/rebound.log; then exit 1; fi
echo 'NLHUD saved layout reloaded and triggered after app restart'

# Check the normal (non-test) startup and the third chapter's own tab on a touch screen.
adb shell am force-stop "$pkg"
adb logcat -c
adb shell am start -n "$component"
wait_log 'NLMOBILE touch OK' 65
sleep 5
adb shell input tap 230 515
sleep 4
adb shell input tap 933 400
sleep 2
adb shell input tap 210 440
wait_log 'NLMOBILE chapter 3' 35
sleep 3
adb exec-out screencap -p > evidence/shield.png
adb logcat -d -s Unity > evidence/shield.log
if grep -E 'Exception:|ERROR: Shader|Shader error' evidence/shield.log; then exit 1; fi

# Touch-select the first prequel and continue into a 3D search.
adb shell am force-stop "$pkg"
adb logcat -c
adb shell am start -n "$component"
wait_log 'NLMOBILE touch OK' 65
sleep 5
adb shell input tap 230 515
sleep 4
adb shell input tap 933 151
sleep 2
adb shell input tap 210 440
wait_log 'NLMOBILE chapter 7' 35
sleep 4
adb shell input tap 670 340
sleep 2
adb shell input tap 670 340
sleep 2
adb exec-out screencap -p > evidence/search.png
adb logcat -d -s Unity > evidence/search.log
if grep -E 'Exception:|ERROR: Shader|Shader error' evidence/search.log; then exit 1; fi
adb shell am force-stop "$pkg"
adb logcat -c
adb shell am start -n "$component" --es northlineTest chronicle
wait_log 'Northline full timeline complete' 200
adb logcat -d -s Unity > evidence/chronicle.log
if grep -E 'Exception:|ERROR: Shader|Shader error' evidence/chronicle.log; then exit 1; fi
grep -F 'Northline timeline player OK' evidence/chronicle.log

# Keep the stationary entrance view as well as the in-motion camera on Android.
for frame in entry_7_0 entry_5_0 timeline_6_6_Tow timeline_7_2_Steer; do
    adb pull "/sdcard/Android/data/$pkg/files/nlbench_$frame.png" "evidence/$frame.png" || echo "No external capture for $frame"
done
if grep -F "Can't add component because class" evidence/chronicle.log; then exit 1; fi
