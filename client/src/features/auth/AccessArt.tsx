// EStudy's reading owl. The wings fold over the eyes for private input.
export function AccessOwl() {
  return (
    <svg
      className="access-owl"
      viewBox="0 0 174 122"
      fill="none"
      aria-hidden="true"
    >
      <g className="owl-sparks">
        <path
          fill="#edac36"
          d="M32 25q1 10 10 11-9 1-10 11-1-10-10-11 9-1 10-11Zm114 41q1 9 9 10-8 1-9 10-1-9-9-10 8-1 9-10Z"
        />
        <path
          fill="#ef8c73"
          d="m52 10 2 6 6 2-6 2-2 6-2-6-6-2 6-2Z"
        />
        <path
          stroke="#44897c"
          strokeWidth="3"
          strokeLinecap="round"
          d="m129 24 5-8m3 15 10-3M22 67l-7-5m5 14-9 1"
        />
      </g>
      <ellipse
        cx="85"
        cy="113"
        rx="54"
        ry="6"
        fill="#675b4a"
        opacity=".13"
      />
      <g
        className="owl-body"
        stroke="#634538"
        strokeWidth="2.3"
        strokeLinejoin="round"
      >
        <path
          fill="#a07655"
          d="m44 48-4-27 25 13q20-9 42 0l25-13-4 27q13 16 10 39c-3 20-25 24-52 24S37 107 34 87q-3-23 10-39Z"
        />
        <path
          fill="#805840"
          stroke="none"
          d="M37 79q12 23 49 20t49-20q2 27-49 30T37 79Z"
        />
        <path
          fill="#fff2d8"
          stroke="none"
          d="M86 49c-19-24-48-7-43 16 3 20 22 23 43 13 21 10 40 7 43-13 5-23-24-40-43-16Z"
        />
        {[66, 106].map(x => (
          <g
            key={x}
            stroke="none"
          >
            <circle
              cx={x}
              cy="60"
              r="15"
              fill="#fff"
            />
            <circle
              cx={x}
              cy="61"
              r="8"
              fill="#342c30"
            />
            <circle
              cx={x + 2}
              cy="58"
              r="2.8"
              fill="white"
            />
            <ellipse
              cx={x + (x < 86 ? -11 : 11)}
              cy="74"
              rx="6"
              ry="3.5"
              fill="#f7a8a0"
            />
          </g>
        ))}
        <path
          fill="#ffbd4c"
          stroke="#bd7024"
          strokeWidth="1.5"
          d="M79 69q7-7 14 0l-7 7Z"
        />
        <path
          fill="#fffbec"
          stroke="#89674e"
          d="M55 83V77q16-2 31 8 15-10 31-8v7"
        />
        <path
          fill="#48a597"
          stroke="#246859"
          d="M53 81q20-1 33 7 13-8 33-7v27q-18-1-33 6-15-7-33-6Z"
        />
        <path
          stroke="#246859"
          d="M86 88v26"
        />
        <path
          stroke="#d5f5e3"
          strokeLinecap="round"
          d="m62 90 15 3m18 0 15-3"
        />
        <path
          stroke="#edac36"
          strokeLinecap="round"
          strokeWidth="5"
          d="m54 111 8 2m56-2-8 2"
        />
        {[false, true].map(mirror => (
          <g
            key={String(mirror)}
            transform={mirror ? 'translate(172 0) scale(-1 1)' : undefined}
          >
            <g className="owl-wing">
              <path
                d="M36 77c-9 8-8 25 5 28 16 4 28-12 20-20-6-6-11-4-15-12"
                fill="#895e43"
                strokeLinecap="round"
              />
              <path
                d="m42 93 3 5m3-8 4 5"
                stroke="#b88d6b"
                strokeLinecap="round"
              />
            </g>
          </g>
        ))}
      </g>
    </svg>
  );
}

const lines = {
  name: 'M20 21v-2a8 7 0 0 0-16 0v2 M16 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0',
  handle:
    'M16 8v5a3 3 0 0 0 6 0 10 10 0 1 0-5 7 M16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0',
  email: 'M4 4h16q2 0 2 2v12q0 2-2 2H4q-2 0-2-2V6q0-2 2-2ZM2 6l10 7L22 6',
  password:
    'M6 10h12q2 0 2 2v7q0 2-2 2H6q-2 0-2-2v-7q0-2 2-2ZM7 10V7a5 5 0 0 1 10 0v3M12 14v3',
  eye: 'M2 12q10-15 20 0-10 15-20 0ZM15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0',
  hide: 'M3 3l18 18M9 5q8-1 13 7l-3 4M6 7l-4 5q5 8 13 7M10 10a3 3 0 0 0 4 4',
  close: 'M6 6l12 12M18 6 6 18',
  next: 'M4 12h16m-6-6 6 6-6 6',
};
export function AccessIcon({ kind }: { kind: keyof typeof lines }) {
  return (
    <svg
      aria-hidden="true"
      width="19"
      height="19"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeLinecap="round"
      strokeLinejoin="round"
      strokeWidth="1.8"
    >
      <path d={lines[kind]} />
    </svg>
  );
}
