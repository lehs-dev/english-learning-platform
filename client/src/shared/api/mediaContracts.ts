import type { components } from './generated/schema.d.ts';

export type VideoPlaybackDto = components['schemas']['VideoPlaybackDto'];

export type MediaAsset = Pick<
  components['schemas']['MediaAssetView'],
  'id' | 'status' | 'revision'
>;

export type StudioMediaAvailability =
  components['schemas']['StudioMediaAvailabilityResponse'];
