export type VideoPlaybackDto = {
  state: 'Ready' | 'Unavailable';
  sessionId: string;
  blockId: string;
  languageCode: string | null;
  accent: string | null;
  licenseCode: string | null;
  attribution: string | null;
  captionAttribution: string | null;
  transcriptAttribution: string | null;
  transcript: string | null;
  videoUrl: string | null;
  captionsUrl: string | null;
  kind?: 'video' | 'audio';
  allowMissingCompanions?: boolean;
};
