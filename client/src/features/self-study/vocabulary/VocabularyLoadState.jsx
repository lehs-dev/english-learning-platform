import { Button } from '../StudyControls.jsx';

export function VocabularyLoadState({ remote, loading }) {
  return (
    <>
      {remote.loading && <p role="status">{loading}</p>}
      {remote.error && (
        <p role="alert">
          {remote.error}{' '}
          <Button onClick={() => remote.reload().catch(() => {})}>
            Thử lại
          </Button>
        </p>
      )}
    </>
  );
}
