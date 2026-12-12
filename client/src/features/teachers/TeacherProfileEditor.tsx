import { readCsrfToken } from '../../shared/api/readCsrfToken.ts';
import type { FormEvent } from 'react';
import { useEffect, useState } from 'react';
import type { CsrfTokenResponse } from '../../shared/api/accountContracts.ts';
import { api, ApiError } from '../../shared/api/client.ts';
import {
  cefrLevels,
  statusLabels,
  teacherProfileError,
  teacherProfilePath,
} from './teacherProfileApi.ts';
import { TeacherProfileCard } from './TeacherProfileCard.tsx';
import type {
  TeacherProfileSuggestions,
  TeacherProfileView,
} from './teacherProfileModels.ts';

export function TeacherProfileEditor({
  accountId,
  academic = false,
  displayName,
}: {
  accountId: string;
  academic?: boolean;
  displayName?: string;
}) {
  const [profile, setProfile] = useState<TeacherProfileView | null>(null);
  const [ready, setReady] = useState(false);
  const [suggestions, setSuggestions] =
    useState<TeacherProfileSuggestions | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [avatarFile, setAvatarFile] = useState<File | null>(null);
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    let active = true;
    setProfile(null);
    setReady(false);
    setError('');
    setAvatarFile(null);
    setSuggestions(null);
    Promise.all([
      api<TeacherProfileView | null>(teacherProfilePath),
      api<TeacherProfileSuggestions | null>(
        teacherProfilePath + '/suggestions'
      ),
    ])
      .then(([value, suggested]) => {
        if (active) {
          setProfile(value);
          setSuggestions(suggested);
          setReady(true);
        }
      })
      .catch(e => {
        if (active) setError(teacherProfileError(e, academic));
      });
    return () => {
      active = false;
    };
  }, [accountId, refresh, academic]);
  async function mutate(path: string, body: object) {
    setBusy(true);
    setError('');
    try {
      setProfile(await api<TeacherProfileView>(path, body));
      setAvatarFile(null);
    } catch (e) {
      setError(teacherProfileError(e, academic));
      if (e instanceof ApiError && [401, 403].includes(e.status)) {
        setProfile(null);
        setReady(false);
      }
    } finally {
      setBusy(false);
    }
  }
  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    void mutate(teacherProfilePath, {
      expectedAccountId: accountId,
      expectedRevision: profile?.revision ?? null,
      displayName: data.get('displayName'),
      introduction: data.get('introduction'),
      specialties: data.get('specialties'),
      experience: data.get('experience'),
      levels: data.getAll('levels'),
      qualifications: data.get('qualifications'),
    });
  }
  async function uploadAvatar(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!avatarFile || !profile || busy) return;
    setBusy(true);
    setError('');
    try {
      const token = readCsrfToken(await api<CsrfTokenResponse>('/auth/csrf'));
      const query = new URLSearchParams({
        expectedAccountId: accountId,
        expectedRevision: profile.revision,
      });
      const response = await fetch(
        `/api/v1${teacherProfilePath}/avatar?${query}`,
        {
          method: 'POST',
          credentials: 'same-origin',
          headers: { 'Content-Type': avatarFile.type, 'X-CSRF-TOKEN': token },
          body: avatarFile,
        }
      );
      const result = await response.json().catch(() => ({}));
      if (!response.ok)
        throw new ApiError(
          response.status,
          result.title || 'Không lưu được ảnh đại diện.',
          result.code
        );
      setProfile(result as TeacherProfileView);
      setAvatarFile(null);
    } catch (e) {
      setError(teacherProfileError(e, academic));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className={academic ? 'study-card' : 'panel'}
      aria-label="Hồ sơ nghề nghiệp"
    >
      <h2>Hồ sơ nghề nghiệp</h2>
      <p>
        Bản đã duyệt sẽ xuất hiện công khai. Giữ email, số điện thoại và thông
        tin cá nhân trong hồ sơ riêng.
      </p>
      {error && (
        <button
          type="button"
          className="btn secondary"
          disabled={busy}
          onClick={() => setRefresh(x => x + 1)}
        >
          Tải lại hồ sơ
        </button>
      )}
      {error && <p role="alert">{error}</p>}
      {!ready && !error && <p role="status">Đang tải...</p>}
      {ready && (
        <>
          {profile && (
            <p role="status">
              {statusLabels[profile.status] ?? profile.status} ·{' '}
              {profile.visible ? 'Đang công khai' : 'Riêng tư'}
            </p>
          )}
          {profile?.reviewReason && (
            <p>Phản hồi kiểm duyệt · {profile.reviewReason}</p>
          )}
          {profile?.approved && (
            <section>
              <h3>Bản đã duyệt</h3>
              <TeacherProfileCard
                profile={profile.approved}
                avatarUrl={`/api/v1${teacherProfilePath}/avatar?approved=true&revision=${profile.revision}`}
              />
            </section>
          )}
          {profile?.status !== 'Pending' && (
            <form
              className={academic ? 'academic-form' : undefined}
              key={profile?.revision ?? 'new'}
              onSubmit={save}
            >
              <label>
                Tên hiển thị
                <input
                  name="displayName"
                  maxLength={160}
                  required
                  defaultValue={profile?.displayName ?? displayName}
                />
              </label>
              <label>
                Giới thiệu
                <textarea
                  name="introduction"
                  maxLength={2000}
                  required
                  defaultValue={
                    profile?.introduction ?? suggestions?.introduction ?? ''
                  }
                />
              </label>
              <label>
                Chuyên môn
                <textarea
                  name="specialties"
                  maxLength={500}
                  required
                  defaultValue={profile?.specialties}
                />
              </label>
              <label>
                Kinh nghiệm
                <textarea
                  name="experience"
                  maxLength={2000}
                  required
                  defaultValue={
                    profile?.experience ?? suggestions?.experience ?? ''
                  }
                />
              </label>
              <label>
                Bằng cấp
                <textarea
                  name="qualifications"
                  maxLength={1000}
                  defaultValue={
                    profile?.qualifications ?? suggestions?.qualifications ?? ''
                  }
                />
              </label>
              <fieldset>
                <legend>Trình độ hỗ trợ (CEFR)</legend>
                <div className="v6-actions">
                  {cefrLevels.map(l => (
                    <label
                      className="academic-checkbox"
                      key={l}
                    >
                      <input
                        type="checkbox"
                        name="levels"
                        value={l}
                        defaultChecked={profile?.levels.includes(l)}
                      />{' '}
                      {l}
                    </label>
                  ))}
                </div>
              </fieldset>
              <button
                className="btn dark"
                disabled={busy}
              >
                Lưu bản nháp
              </button>
            </form>
          )}
          {profile && (
            <div className="stack">
              {profile.hasAvatar && (
                <img
                  className="academic-avatar-preview"
                  alt="Ảnh đại diện trong bản hiện tại"
                  src={`/api/v1${teacherProfilePath}/avatar?revision=${profile.revision}`}
                />
              )}
              {profile.status !== 'Pending' && (
                <form
                  key={profile.revision}
                  className={academic ? 'academic-form' : undefined}
                  onSubmit={uploadAvatar}
                >
                  <label>
                    Ảnh đại diện
                    <input
                      type="file"
                      accept="image/png,image/jpeg,image/webp"
                      onChange={event =>
                        setAvatarFile(event.target.files?.[0] ?? null)
                      }
                    />
                  </label>
                  <div className="v6-actions">
                    <button
                      className="btn"
                      disabled={busy || !avatarFile}
                    >
                      Tải ảnh đại diện
                    </button>
                    {profile.hasAvatar && (
                      <button
                        type="button"
                        className="btn"
                        disabled={busy}
                        onClick={() => {
                          setAvatarFile(null);
                          void mutate(teacherProfilePath + '/avatar/remove', {
                            expectedAccountId: accountId,
                            expectedRevision: profile.revision,
                          });
                        }}
                      >
                        Gỡ ảnh khỏi bản nháp
                      </button>
                    )}
                  </div>
                </form>
              )}
            </div>
          )}
          <div className="v6-actions">
            {profile?.status === 'Draft' && (
              <button
                className="btn"
                disabled={busy}
                onClick={() =>
                  void mutate(teacherProfilePath + '/submit', {
                    expectedAccountId: accountId,
                    expectedRevision: profile.revision,
                  })
                }
              >
                Gửi duyệt hồ sơ
              </button>
            )}
            {profile && (profile.visible || profile.status === 'Pending') && (
              <button
                className="btn secondary"
                disabled={busy}
                onClick={() =>
                  void mutate(teacherProfilePath + '/hide', {
                    expectedAccountId: accountId,
                    expectedRevision: profile.revision,
                  })
                }
              >
                {profile.status === 'Pending'
                  ? 'Rút bản gửi duyệt'
                  : 'Ẩn hồ sơ công khai'}
              </button>
            )}
          </div>
        </>
      )}
    </section>
  );
}
