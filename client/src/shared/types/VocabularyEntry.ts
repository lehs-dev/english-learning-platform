export type VocabularyEntry = {
  id: string;
  displayTerm: string;
  normalizedTerm: string;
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
