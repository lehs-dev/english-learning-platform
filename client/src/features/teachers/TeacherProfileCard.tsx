import { publicTeacherProfilePath } from './teacherProfileApi.ts';
import type { PublicTeacherProfile } from './teacherProfileModels.ts';

export function TeacherProfileCard({
  profile,
  avatarUrl,
}: {
  profile: PublicTeacherProfile;
  avatarUrl?: string;
}) {
  return (
    <div className="stack">
      {profile.hasAvatar && (
        <img
          className="academic-avatar-preview"
          alt={`Ảnh đại diện ${profile.displayName}`}
          src={
            avatarUrl ??
            `/api/v1${publicTeacherProfilePath}/${profile.id}/avatar`
          }
        />
      )}
      <h3 className="breakable">{profile.displayName}</h3>
      <p>{profile.levels.join(' · ')}</p>
      <p className="breakable">{profile.introduction}</p>
      <p className="breakable">
        <strong>Chuyên môn:</strong> {profile.specialties}
      </p>
      <p className="breakable">
        <strong>Kinh nghiệm tự khai:</strong> {profile.experience}
      </p>
      {profile.qualifications && (
        <p className="breakable">
          <strong>Bằng cấp:</strong> {profile.qualifications}
        </p>
      )}
    </div>
  );
}
