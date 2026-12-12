import { useState } from 'react';
import { AudioButton, Button } from '../StudyControls.jsx';

export function useStudyAudio({ activity, sample, data, onPlay }) {
  const [rate, setRate] = useState(1);
  const videoTest = activity.module === 'Video';
  const [heard, setHeard] = useState('');
  const speechRequired =
    (activity.module === 'Typing' && activity.mode === 'listen') ||
    (activity.module === 'Pronunciation' && activity.mode === 'contrast') ||
    (videoTest && (activity.mode === 'dictation' || activity.mode === 'quiz'));
  const sampleKey =
    sample &&
    JSON.stringify([sample.id, sample.cue ?? sample.audio, data.accent]);
  const audioBlocked = speechRequired && heard !== sampleKey;
  function audioSample() {
    if (onPlay && sample?.cue != null)
      return (
        <Button
          onClick={() => onPlay(sample.cue, rate, () => setHeard(sampleKey))}
        >
          🔊 Phát đoạn video
        </Button>
      );
    return (
      <AudioButton
        key={sampleKey}
        text={sample?.audio}
        data={data}
        rate={rate}
        onEnd={() => setHeard(sampleKey)}
      />
    );
  }

  return {
    rate,
    setRate,
    speechRequired,
    audioBlocked,
    player: sample ? audioSample() : null,
    available: Boolean(sample?.audio || (onPlay && sample?.cue != null)),
  };
}
