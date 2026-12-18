// Only exercised by the mock server for its authored examples. Never synthesize request input.
import { createRequire } from 'node:module';
const load = createRequire(import.meta.url);
function wav(text, accent) {
  const speaker = load('mespeak');
  if (!speaker.isConfigLoaded()) {
    speaker.loadConfig(load('mespeak/src/mespeak_config.json'));
    speaker.loadVoice(load('mespeak/voices/en/en-us.json'));
    speaker.loadVoice(load('mespeak/voices/en/en-rp.json'));
  }
  return Buffer.from(
    speaker.speak(text, {
      voice: accent === 'US' ? 'en/en-us' : 'en/en-rp',
      speed: 145,
      rawdata: 'arraybuffer',
    })
  );
}
export function sample(
  db,
  text,
  accent = 'US',
  dictionary = false,
  assetId = db.id()
) {
  let bytes;
  db.assets.set(assetId, {
    asset: {
      assetId,
      kind: 'Audio',
      purpose: 'Lesson',
      durationMs: null,
      state: 'Ready',
    },
    dictionary,
    type: 'audio/wav',
    get data() {
      return (bytes ??= wav(text, accent));
    },
  });
  return assetId;
}
