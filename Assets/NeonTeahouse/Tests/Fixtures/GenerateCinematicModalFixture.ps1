# Synthetic 2-second test pattern plus quiet sine wave. This is not a game cutscene.
# The production catalog never references this fixture; only PlayMode tests load it by asset path.
$ErrorActionPreference = 'Stop'
$fixtureOutput = Join-Path $PSScriptRoot 'cinematic-modal-audio-test.mp4'
& ffmpeg -hide_banner -loglevel error -y -f lavfi -i 'testsrc2=size=320x180:rate=30:duration=2' -f lavfi -i 'sine=frequency=330:sample_rate=48000:duration=2' -af 'volume=0.05' -c:v libx264 -preset veryfast -pix_fmt yuv420p -c:a aac -b:a 64k -movflags +faststart -shortest $fixtureOutput
if ($LASTEXITCODE -ne 0) { throw "Test fixture generation failed: $LASTEXITCODE" }
