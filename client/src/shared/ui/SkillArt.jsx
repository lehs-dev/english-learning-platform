// Static, decorative artwork shared by the lesson, course and landing views.
const drawing = {
  Train: (
    <g
      stroke="#214958"
      strokeWidth="4"
      strokeLinejoin="round"
    >
      <path
        d="M9 114h168"
        strokeLinecap="round"
      />
      <circle
        cx="52"
        cy="102"
        r="10"
        fill="#fff9dc"
      />
      <circle
        cx="128"
        cy="102"
        r="10"
        fill="#fff9dc"
      />
      <path
        d="M29 50Q29 40 40 40h74q20 0 33 18l22 31q6 12-8 12H28Z"
        fill="#fff8e6"
      />
      <path
        d="M31 83h130l8 11H31Z"
        fill="#eb7972"
        stroke="none"
      />
      <path
        d="M119 51h21l15 21h-36Z"
        fill="#5fb7bb"
      />
      {[40, 66, 92].map(x => (
        <rect
          key={x}
          x={x}
          y="51"
          width="16"
          height="20"
          rx="4"
          fill="#8bd3da"
        />
      ))}
      <path
        d="M60 40 77 21h24L84 40"
        fill="#ffc457"
      />
      <path
        d="M8 65h9M4 83h13"
        strokeLinecap="round"
      />
    </g>
  ),
  Cafe: (
    <g>
      <ellipse
        cx="92"
        cy="111"
        rx="74"
        ry="13"
        fill="#786499"
      />
      <path
        fill="none"
        d="M126 56h21q36 5-4 36h-25"
        strokeWidth="11"
        stroke="#fff8ea"
      />
      <path
        d="M30 40h108q0 73-54 73T30 40"
        fill="#fff7df"
      />
      <ellipse
        cx="84"
        cy="42"
        rx="52"
        ry="10"
        fill="#774730"
      />
      <path
        stroke="#fff7df"
        strokeWidth="5"
        fill="none"
        d="M74 33q-14-9 0-25m20 21q-9-8 0-22"
      />
      <path
        fill="#e47761"
        d="M69 70q4-12 15-3 15-10 16 3 0 8-16 21-15-13-15-21"
      />
    </g>
  ),
  Shopping: (
    <g>
      <path
        d="M40 41h98l16 77H29z"
        fill="#eb759e"
      />
      <path
        d="M65 50V35q0-40 46-17l3 32"
        fill="none"
        stroke="#a04e82"
        strokeWidth="9"
      />
      <path
        d="M106 63h55l8 56h-69"
        fill="#ffcf79"
      />
      <path
        d="M118 72q20 36 31 0"
        stroke="white"
        fill="none"
        strokeWidth="5"
      />
    </g>
  ),
  Health: (
    <g>
      <path
        d="M71 41V17h48v24"
        stroke="#716447"
        strokeWidth="9"
        fill="none"
      />
      <rect
        x="27"
        y="32"
        width="136"
        height="84"
        rx="13"
        fill="#45a386"
      />
      <path
        d="M66 73h58M95 45v57"
        stroke="#fff9ec"
        strokeWidth="16"
      />
      <path
        d="M26 103h32l6-12 14 28 8-17h65"
        fill="none"
        stroke="#ff9c89"
        strokeWidth="5"
      />
    </g>
  ),
  Nature: (
    <g>
      <circle
        cx="84"
        cy="66"
        r="55"
        fill="#82bbd2"
      />
      <path
        d="m40 34 37-12 13 14-22 15-6 18-31-10zm45 31 33 8-12 37-10 7-6-20-13-12z"
        fill="#a3d49d"
      />
      <path
        d="M116 118q-7-56 56-74 7 64-56 74"
        fill="#27806a"
      />
      <path
        d="m116 118 41-54"
        stroke="#fff9da"
        strokeWidth="4"
      />
    </g>
  ),
  Briefcase: (
    <g>
      <path
        d="M71 46V19h48v27"
        stroke="#944532"
        strokeWidth="10"
        fill="none"
      />
      <rect
        x="22"
        y="35"
        width="146"
        height="81"
        rx="9"
        fill="#cb5737"
      />
      <path
        d="M22 61q73 32 146 0V35H22"
        fill="#ec855c"
      />
      <rect
        x="83"
        y="70"
        width="24"
        height="21"
        rx="4"
        fill="#ffdc8a"
      />
    </g>
  ),
  Home: (
    <g>
      <path
        fill="#fff5d7"
        d="M39 62h112v59H39z"
      />
      <path
        fill="#da795e"
        d="m18 66 77-60 77 60-13 5-64-35-64 35z"
      />
      <path
        fill="#dfa94b"
        d="M79 80h32v41H79z"
      />
      <path
        fill="#81b5c6"
        d="M49 75h20v21H49zm72 0h20v21h-20z"
      />
    </g>
  ),
  Dictionary: (
    <g transform="rotate(-4 95 70)">
      <path
        fill="#977336"
        d="M13 19q40-6 82 8 41-14 82-8v99q-43-3-82 7-39-10-82-7z"
      />
      <path
        fill="#fffbed"
        d="M21 10q44-4 74 14 30-18 74-14v94q-43-4-74 13-31-17-74-13z"
      />
      <path
        stroke="#cebf94"
        strokeWidth="4"
        d="M95 24v93M33 60h48M33 72h43M33 84h39m34-43h51m-51 13h53m-53 13h44m-44 13h44"
      />
      <path
        fill="#ca4470"
        d="M143 10h10v119l-5-9-5 9z"
      />
      <text
        x="32"
        y="47"
        fontWeight="700"
        fontSize="22"
        fill="#6a5127"
      >
        Aa
      </text>
    </g>
  ),
  Friends: (
    <g>
      <circle
        cx="63"
        cy="50"
        r="27"
        fill="#fff2ca"
      />
      <circle
        cx="127"
        cy="50"
        r="27"
        fill="#ffdcba"
      />
      <path
        fill="#5c9ac8"
        d="M14 119q3-46 48-46t46 46z"
      />
      <path
        fill="#ce5681"
        d="M82 119q3-46 48-46t46 46z"
      />
      <path
        d="M70 94q4-20 25-5 20-15 25 5 0 12-25 27-25-15-25-27"
        fill="#fff7f2"
      />
    </g>
  ),
  Messages: (
    <g>
      <rect
        x="12"
        y="10"
        width="125"
        height="82"
        rx="24"
        fill="#fffcf4"
      />
      <path
        stroke="#74a0b9"
        strokeWidth="9"
        d="M34 34h78M34 51h39"
      />
      <path
        d="M77 49h89q12 0 12 13v44q0 12-15 12h-7v16l-21-16H77q-12 0-12-14V62q0-13 12-13"
        fill="#4b908a"
      />
      <path
        stroke="white"
        strokeWidth="12"
        strokeDasharray="12"
        d="M91 83h61"
      />
    </g>
  ),
  Bell: (
    <g>
      <circle
        cx="94"
        cy="107"
        r="19"
        fill="#ae592a"
      />
      <path
        d="M32 103C61 85 32 20 95 20s34 65 63 83z"
        fill="#ffbd53"
      />
      <path
        stroke="#fff1c1"
        strokeWidth="9"
        fill="none"
        d="M63 80q0-39 24-41"
      />
      <circle
        cx="136"
        cy="31"
        r="24"
        fill="#cf4646"
      />
    </g>
  ),
  Teacher: (
    <g transform="rotate(-5 95 69)">
      <rect
        x="25"
        y="10"
        width="140"
        height="99"
        rx="10"
        fill="#c18b53"
      />
      <rect
        x="32"
        y="17"
        width="126"
        height="85"
        rx="6"
        fill="#2c756b"
      />
      <path
        stroke="#fff2cf"
        strokeWidth="5"
        strokeLinecap="round"
        d="M52 74h44m-44 12h28"
      />
      <text
        x="50"
        y="57"
        fill="#fef7df"
        fontSize="31"
        fontWeight="700"
      >
        ABC
      </text>
      <path
        d="M102 88q34-34 64-5v20q-36-21-64 2z"
        fill="#f6b54b"
      />
      <path
        d="m83 70 46-25 53 17-48 22z"
        fill="#294860"
      />
      <path
        d="M168 65v35"
        stroke="#ffe599"
        strokeWidth="5"
      />
    </g>
  ),
  Vocabulary: (
    <g transform="rotate(9 95 70)">
      <rect
        x="48"
        y="13"
        width="94"
        height="112"
        rx="11"
        fill="#65509d"
      />
      <rect
        x="53"
        y="98"
        width="87"
        height="21"
        rx="5"
        fill="#fff8e4"
      />
      <rect
        x="48"
        y="9"
        width="94"
        height="97"
        rx="9"
        fill="#9075cf"
      />
      <path
        d="M62 10v96"
        stroke="#7458b0"
        strokeWidth="6"
      />
      <path
        d="M76 45h52m-52 13h34"
        stroke="#f5eeff"
        strokeWidth="7"
      />
      <path
        d="M110 110v21l8-8 8 8v-21"
        fill="#f59964"
      />
    </g>
  ),
  Settings: (
    <g transform="rotate(5 95 69)">
      <rect
        x="17"
        y="19"
        width="156"
        height="100"
        rx="14"
        fill="#569c8c"
      />
      <rect
        x="17"
        y="12"
        width="156"
        height="100"
        rx="14"
        fill="#fffbef"
      />
      <circle
        cx="58"
        cy="47"
        r="17"
        fill="#f5ac64"
      />
      <path
        d="M30 94a28 26 0 0 1 56 0"
        fill="#368578"
      />
      <path
        d="M99 46h57M99 65h32M99 84h46"
        stroke="#99cbbd"
        strokeWidth="7"
        strokeLinecap="round"
      />
    </g>
  ),
  Typing: (
    <g transform="rotate(-8 94 74)">
      <rect
        x="52"
        y="8"
        width="89"
        height="68"
        rx="10"
        fill="#fffef6"
      />
      <path
        d="M67 23h44M67 34h57M67 45h25"
        stroke="#73a5c3"
        strokeWidth="5"
        strokeLinecap="round"
      />
      <rect
        x="19"
        y="56"
        width="152"
        height="68"
        rx="14"
        fill="#315c7a"
      />
      <rect
        x="19"
        y="50"
        width="152"
        height="66"
        rx="14"
        fill="#679dcc"
      />
      {[0, 1, 2].map(y => (
        <g key={y}>
          {Array.from({ length: y === 2 ? 2 : 7 }, (_, x) => (
            <rect
              key={x}
              x={29 + x * 19}
              y={59 + y * 17}
              width="14"
              height="12"
              rx="3"
              fill={x === 6 ? '#ffc477' : '#f5fbff'}
            />
          ))}
        </g>
      ))}
      <rect
        x="67"
        y="93"
        width="70"
        height="12"
        rx="4"
        fill="#fff"
      />
      <rect
        x="143"
        y="93"
        width="14"
        height="12"
        rx="3"
        fill="#ffd185"
      />
    </g>
  ),
  Grammar: (
    <g transform="rotate(7 95 65)">
      <rect
        x="53"
        y="9"
        width="93"
        height="117"
        rx="9"
        fill="#be6235"
      />
      <rect
        x="47"
        y="6"
        width="93"
        height="115"
        rx="9"
        fill="#fffcf0"
      />
      <path
        d="M67 7v113"
        stroke="#f4c7ab"
        strokeWidth="2"
      />
      {[22, 43, 64, 85, 106].map(y => (
        <path
          key={y}
          d={'M41 ' + y + 'h12'}
          stroke="#385e59"
          strokeWidth="6"
          strokeLinecap="round"
        />
      ))}
      <text
        x="76"
        y="53"
        fill="#bf5b31"
        fontSize="35"
        fontWeight="850"
      >
        Aa
      </text>
      <path
        d="M77 67h43M77 80h33M77 93h40"
        stroke="#edb787"
        strokeWidth="5"
        strokeLinecap="round"
      />
      <g transform="translate(152 28) rotate(22)">
        <rect
          width="16"
          height="77"
          rx="4"
          fill="#ffb648"
        />
        <path
          d="M0 12h16"
          stroke="#1f7568"
          strokeWidth="7"
        />
        <path
          d="M0 77h16l-8 15z"
          fill="#684936"
        />
      </g>
    </g>
  ),
  Pronunciation: (
    <g strokeLinecap="round">
      {[30, 22, 46, 22, 32, 18, 44, 26].map((h, i) => (
        <path
          key={i}
          d={
            'M' +
            (i < 4 ? 10 + i * 11 : 147 + (i - 4) * 11) +
            ' ' +
            (64 - h / 2) +
            'v' +
            h
          }
          stroke="#56b6aa"
          strokeWidth="6"
        />
      ))}
      <path
        d="M58 55a37 37 0 0 0 74 0M95 93v22m-22 2h44"
        fill="none"
        stroke="#29635e"
        strokeWidth="9"
      />
      <rect
        x="69"
        y="7"
        width="52"
        height="73"
        rx="26"
        fill="#31968e"
      />
      <path
        d="M72 31h13m-13 11h10m-10 11h13m20-22h13m-10 11h10m-13 11h13"
        stroke="#c2eee0"
        strokeWidth="5"
      />
      <circle
        cx="95"
        cy="65"
        r="5"
        fill="#ffe599"
      />
    </g>
  ),
  Reading: (
    <g transform="rotate(-5 95 65)">
      <path
        d="M18 28q42-9 77 8 40-17 77-8v88q-42-9-77 6-36-15-77-6z"
        fill="#247368"
      />
      <path
        d="M26 19q36-8 69 9 33-17 69-9v87q-36-7-69 7-33-14-69-7z"
        fill="#fffdf0"
      />
      <path
        d="M95 28v85"
        stroke="#e6d7b5"
        strokeWidth="3"
      />
      <path
        d="M41 41l40 4M41 55l40 4M41 69l26 3M109 60l40-5M109 74l40-5M109 88l22-3"
        stroke="#8fc7ac"
        strokeWidth="5"
        strokeLinecap="round"
      />
      <path
        d="M126 17v33l9-8 9 6V15"
        fill="#f09066"
      />
    </g>
  ),
  Video: (
    <g transform="rotate(-6 95 70)">
      <rect
        x="33"
        y="39"
        width="124"
        height="78"
        rx="13"
        fill="#a34167"
      />
      <rect
        x="33"
        y="33"
        width="124"
        height="78"
        rx="13"
        fill="#db7392"
      />
      <g transform="rotate(-8 33 38)">
        <rect
          x="33"
          y="21"
          width="124"
          height="20"
          rx="4"
          fill="#374e5c"
        />
        <path
          d="M47 41l12-20h15L62 41m17 0 12-20h15L94 41m17 0 12-20h15l-12 20"
          fill="#fff6da"
        />
      </g>
      <circle
        cx="95"
        cy="75"
        r="26"
        fill="#fff9ee"
      />
      <path
        d="M88 61v28l21-14Z"
        fill="#ae466d"
      />
    </g>
  ),
  Roadmap: (
    <g>
      <path
        d="M14 41 63 24l57 16 55-14v78l-55 14-57-16-49 17Z"
        fill="#fff5d9"
      />
      <path
        d="M63 24v78l57 16V40Z"
        fill="#f8d594"
      />
      <path
        d="M32 83q23-32 49-16T142 54"
        stroke="#267e72"
        fill="none"
        strokeDasharray="5 7"
        strokeLinecap="round"
        strokeWidth="5"
      />
      <circle
        cx="32"
        cy="83"
        r="9"
        fill="#247363"
      />
      <path
        d="M145 66q-24-23-24-38a24 24 0 1 1 48 0q0 15-24 38"
        fill="#e98256"
      />
      <circle
        cx="145"
        cy="28"
        r="9"
        fill="#fff9f3"
      />
    </g>
  ),
  Progress: (
    <g>
      <path
        d="M60 30H34q2 38 43 40m52-40h27q-2 38-44 40M95 76v28"
        stroke="#bc7932"
        strokeWidth="9"
        fill="none"
      />
      <path
        d="M56 14h78q1 70-39 70T56 14"
        fill="#f6ae40"
      />
      <path
        d="m95 24 7 13 15 2-11 11 3 15-14-8-14 8 3-15-11-11 15-2Z"
        fill="#fff5d4"
      />
      <rect
        x="65"
        y="100"
        width="60"
        height="18"
        rx="5"
        fill="#2d6f69"
      />
    </g>
  ),
};

export function SkillArt({ kind }) {
  return (
    <svg
      className="skill-art"
      viewBox="0 0 190 138"
      aria-hidden="true"
    >
      <ellipse
        cx="95"
        cy="119"
        rx="76"
        ry="10"
        fill="currentColor"
        opacity=".1"
      />
      <g className="skill-drawing">{drawing[kind] || drawing.Reading}</g>
      <path
        className="skill-spark"
        d="m24 8 3 10 10 3-10 3-3 10-3-10-10-3 10-3Zm142 70 3 8 8 3-8 3-3 8-3-8-8-3 8-3Z"
        fill="#ffb240"
      />
    </svg>
  );
}
