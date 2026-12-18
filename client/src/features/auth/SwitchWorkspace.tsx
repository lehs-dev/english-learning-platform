import { useAccount } from '../../shared/api/session';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { go } from '../../shared/navigation/useHashRoute';
import { Remote, Status } from '../../shared/ui/Remote';

export function SwitchWorkspace() {
  const { user, refresh } = useAccount(),
    job = useCommand();
  const enabled =
    import.meta.env.MODE !== 'mock' &&
    user?.emailVerified &&
    user.nextStep !== 'Admin';
  const data = useQuery('getWorkspaceOptions', enabled ? {} : null);
  if (!enabled) return null;
  return (
    <Remote data={data}>
      {({ alternative, stamp }) =>
        alternative ? (
          <section className="paper mint">
            <h2>Không gian của bạn</h2>
            <p>
              Giữ nguyên lớp học và lịch sử tự học. Khi chuyển, các tab sẽ tải
              lại và phiên trên thiết bị khác sẽ kết thúc.
            </p>
            <button
              className="primary"
              disabled={job.busy}
              onClick={() =>
                job.run(
                  'switchWorkspace',
                  { body: { destination: alternative, expectedStamp: stamp } },
                  () => {
                    go('/');
                    refresh();
                  },
                  () => {
                    data.reload();
                    return false;
                  }
                )
              }
            >
              {alternative === 'Learner'
                ? 'Chuyển sang tự học'
                : 'Chuyển sang giảng dạy'}
            </button>
            <Status job={job} />
          </section>
        ) : null
      }
    </Remote>
  );
}
