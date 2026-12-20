# Windows Vulkan and OpenGL Runtime

SwitchRecomp by MZ Labs. Based on [v190](https://github.com/SwitchRECOMP-Dev/SwitchRECOMP/releases/tag/v190), including its vendored ScarletNX renderer. Frontend path options, the OpenGL import and Windows Opus compatibility shim come from the [edremix portable release 1.2.8](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/tag/v1.2.8). Preserve LICENSE.txt, NOTICE.txt, the startup screen and the notices in runtime/snxvk.

## FPS Counter

Press F2 to toggle the top-right counter or set `show_fps=1` under Display. It defaults to off. F4 controls the frame limit independently. The counter shows successful OpenGL swaps or Vulkan presentations per second, rounded over the last sampling interval (at least one second). It includes stalls and any generated frames. It does not measure monitor refresh or guest simulation speed.

## Controller Input

The Windows backend combines keyboard input and the first available XInput pad into one player. The HID service selects a single supported controller for that player, preferring Handheld in portable mode and No. 1 in docked mode. When the game only accepts No. 1, the runtime chooses a Pro Controller or paired Joy-Con. Inactive histories advance with disconnected samples. The controller applet returns the selected id.

Previously the same input was delivered on both No. 1 and Handheld. In Art of Balance 1.1 this could join a second player. The pointers were initially superimposed and separated when one grabbed a shape.

To check the HID histories on macOS, compile and run the test below. It exercises player selection, button and stick routing, and ring wraparound. To verify in game, enter Arcade 1.1 and move a shape away from its starting position. A single hand should follow it.

~~~sh
cc -Iruntime -O2 -Wl,-dead_strip -fsanitize=address,undefined tests/test_hid.c -o /tmp/swr-test-hid
/tmp/swr-test-hid
~~~

## Cross-Compile From macOS

Use LLVM-MinGW 23.1.8 UCRT with its bin directory first on PATH, native C compiler tools, Python 3 and glslang. Run from a clean checkout. Use the Windows archive of SwitchRecomp v190 for its Opus library. No game files are required to build the runtime.

~~~sh
set -eu
mkdir -p runtime/opus/win runtime/snxvk/deps
unzip -p "$SWR_V190_ZIP" '*/runtime/opus/win/libopus.a' > runtime/opus/win/libopus.a
echo 'ee015938bf74116b0e30f93cef2ccf389f430c119b27901c2a0f4badf46db4c4  runtime/opus/win/libopus.a' | shasum -a 256 -c -
(
  cd runtime/snxvk/deps
  curl -fsSL https://codeload.github.com/KhronosGroup/Vulkan-Headers/tar.gz/refs/tags/v1.4.365 -o Vulkan-Headers.tar.gz
  curl -fsSL https://codeload.github.com/GPUOpen-LibrariesAndSDKs/VulkanMemoryAllocator/tar.gz/refs/tags/v3.4.0 -o VulkanMemoryAllocator.tar.gz
  curl -fsSL https://codeload.github.com/zeux/volk/tar.gz/refs/tags/vulkan-sdk-1.4.363.0 -o volk.tar.gz
  shasum -a 256 -c - <<'SUMS'
ed832b3292cce324ebba6522fd2d3004bf1b797fa49bfbcad0b302ff23d56abc  Vulkan-Headers.tar.gz
822aa850c6ce77346ae96a8a1d351d52e77e85929f35363849a0a4e638e0a2a1  VulkanMemoryAllocator.tar.gz
1547d8d74395d4048fb3f4a6313da56db626e89b55db238d0d7e8944c8a645f3  volk.tar.gz
SUMS
  for archive in *.tar.gz
  do
    tar -xzf "$archive"
  done
  cd ..
  SWR_NO_DLSS=1 python3 build_llvm.py
)
unset SWR_NO_SNXVK
python3 switchrecomp.py --build-runtime --target win64 --backend win32 --cc "$(command -v x86_64-w64-mingw32-clang)" -O 2
~~~

The output is bin/runtime_win64_win32.exe. Use the original game code DLL and data with this host. Existing game saves are independent of the renderer. The new Vulkan cache directory is vulkan_forward2. OpenGL uses a separate shader pack version.

## What Changed

- The SPIR-V translator emits structured selections for supported forward branches. The general dispatcher remains available for loops. An early Vulkan device loss on Vega 11 disappeared with this change.
- Pixel-coordinate 2D fragment samples use the guest image dimensions. Depth transfers to R32F stay on the GPU. On hardware without a suitable depth blit the Vulkan path gathers the depth plane using a buffer and compute work.
- Square RG16F targets keep their native grid. A nearest sample offset by one guest texel must reach the adjacent simulation cell. This format and shape test is a heuristic and can increase the cost of unrelated square targets.
- OpenGL reclaims retired resources under pressure. The log separates inline compilations from shader binary loads. Vulkan logs successful presents per five-second interval, the slowest gap, shader translations and pipeline creations. Background cache reconstruction is reported separately. These counters do not measure display scanout.
- An optional streamed music mix reads compatible stereo Opus tracks when aob_music_volume is set to a positive value up to 1. This is a title-specific bridge for missing music in the ordinary mix. Leave it unset for other titles.
- A generated neutral JPEG supplies the local account image. The test input syntax adds an optional duration in milliseconds to ms:hexmask. Bits 40 through 43 control the stick and bit 48 requests a capture. SWR_MIX_METER=1 logs pre-device signal peaks. SWR_TEST_EXIT_FATAL=1 makes a diagnostic run exit on a fatal error.

## Verification

Run sh tests/run_audio.sh for the sanitizer and recording clock checks. This standalone test omits the optional Opus bridge. Validate the renderer separately with a user-supplied game. For Art of Balance 1.1 on Windows 11 with Vega 11, use a 1280x720 window, handheld mode, resolution=0.6, renderer=vulkan_native, shader_thread=0, vk_record_thread=0, vk_trace=0 and vk_gpu_sync=0. Enable the 60 FPS cap and disable frame generation. Repeat the same route with the runtime cache populated. Compare the map and Arcade 1.1 after transitions. Check water, pick up a shape, rotate and release it on the platform. Repeat with renderer=opengl. Both backends passed that route on the test PC. Vulkan used less shared GPU memory in this test. The scope excludes other games, completion of the campaign, physical audio evaluation and other GPU drivers.
