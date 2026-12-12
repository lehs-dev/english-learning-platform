const NAV_ICONS = {
  overview: '⌂',
  courses: '▤',
  resources: '▧',
  bank: '?',
  exams: '☑',
  students: '♧',
  assignments: '▣',
  schedule: '◷',
  qa: '◌',
  reports: '▥',
  notifications: '♢',
  profile: '☺',
  users: '♧',
  accounts: '♙',
  roles: '⚿',
  cms: '▦',
  review: '✓',
  enrollments: '▤',
  results: '▥',
  orders: '₫',
  tickets: '⚑',
  audit: '≡',
};

export function NavIcon({ id }) {
  return (
    <span
      className="v6-nav-icon"
      aria-hidden="true"
    >
      {NAV_ICONS[id] || '•'}
    </span>
  );
}
