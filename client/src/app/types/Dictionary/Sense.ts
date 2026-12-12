// The dictionary projection omits the normalized term used in collection recall.
export type Sense = {
  id: string;
  displayTerm: string;
  languageCode: string;
  senseKey: string;
  meaning: string;
  partOfSpeech: string | null;
  ipa: string | null;
  example: string | null;
  source: string;
  licenseCode: string;
  attribution: string;
  audioUrl: string | null;
  audioAccent: string | null;
  audioSource: string | null;
  audioLicenseCode: string | null;
  audioAttribution: string | null;
};
