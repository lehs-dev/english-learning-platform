// Development-only browser fixture; not referenced by the application entry point.
import { createRoot } from 'react-dom/client';
import {
  VideoPlayback,
  type VideoPlaybackDto,
} from '../src/shared/media/VideoPlayback.tsx';
const sessionId = '11111111-1111-1111-1111-111111111111';
const blockId = '22222222-2222-2222-2222-222222222222';
const path = '/api/v1/sessions/' + sessionId + '/video/' + blockId;
const mode = new URLSearchParams(location.search).get('mode');
const media: VideoPlaybackDto = {
  state: mode === 'unavailable' ? 'Unavailable' : 'Ready',
  sessionId,
  blockId,
  languageCode: 'en',
  accent: 'US',
  licenseCode: 'Test-only',
  attribution: 'EStudy synthetic fixture',
  captionAttribution: 'EStudy synthetic fixture',
  transcriptAttribution: 'EStudy synthetic fixture',
  transcript: 'Blue screen; synthetic tone. No spoken dialogue.',
  videoUrl:
    mode === 'external' ? 'https://example.invalid/media' : path + '/content',
  captionsUrl: mode === 'missing-caption' ? null : path + '/captions',
};
createRoot(document.getElementById('root')!).render(
  <VideoPlayback media={media} />
);
