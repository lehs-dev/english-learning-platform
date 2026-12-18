import { InkInput } from '../../shared/ui/InkInput';
import { FeedbackMark } from '../../shared/ui/FeedbackMark';
import { trialSteps, trialNotes } from './trialContent';
import { useRef, useState, useEffect } from 'react';
import {
  diffAnswerWords,
  normalizeAnswerText,
} from '../../shared/formatting/answerText.ts';
import { Brand } from '../../shared/ui/Brand.jsx';
import { SkillArt } from '../../shared/ui/SkillArt.jsx';
import { skillByRoute } from '../self-study/StudyUI.jsx';
import { contentDefault } from '../self-study/data/authoredCatalog.js';

import '../../styles/landing.css';

function WordGuide({ phrase, answer }) {
  const [selected, choose] = useState(0);
  const tokens = phrase.split(' ');
  const spoken = tokens.map(normalizeAnswerText);
  const typed = normalizeAnswerText(answer).split(' ');
  return (
    <div className="trial-guide">
      <div
        role="group"
        aria-label="Khám phá từng từ"
      >
        {tokens.map((word, i) => {
          const [ipa, part] = trialNotes[spoken[i]];
          const entered = typed[i];
          const status = !entered
            ? ''
            : entered === spoken[i]
              ? 'match'
              : i === typed.length - 1 && spoken[i].startsWith(entered)
                ? 'partial'
                : 'revise';
          return (
            <button
              key={i}
              type="button"
              aria-pressed={selected === i}
              onClick={() => choose(i)}
              data-status={status}
            >
              <small>/{ipa}/</small>
              <b>{word}</b>
              <small>{part}</small>
              {status === 'match' && <i aria-label="Khớp">✓</i>}
              {status === 'revise' && <i aria-label="Kiểm tra lại">!</i>}
            </button>
          );
        })}
      </div>
      <p>
        <b>{tokens[selected]}</b> · {trialNotes[spoken[selected]][2]}
      </p>
    </div>
  );
}

function Trial({ sentences, open }) {
  const [outcomes, setOutcomes] = useState([]);
  const [answer, setAnswer] = useState('');
  const [feedback, setFeedback] = useState('');
  const [hint, setHint] = useState(false);
  const input = useRef(null);
  const heading = useRef(null);
  const list = sentences.length ? sentences : [['Hello!', 'Xin chào!']];
  const pair = list[outcomes.length];
  const complete = !pair;
  const guided = sentences === trialSteps;
  const player = useRef(null);
  const [soundError, setSoundError] = useState(false);
  function listen() {
    const audio = player.current;
    if (!audio) return;
    setSoundError(false);
    audio.currentTime = 0;
    audio.play().catch(e => {
      if (e.name !== 'AbortError') setSoundError(true);
    });
    input.current?.focus();
  }
  const [sample, show] = useState(guided);
  const composing = useRef(false);

  function advance(outcome) {
    setSoundError(false);
    setOutcomes([...outcomes, outcome]);
    setAnswer('');
    setFeedback('');
    setHint(false);
    show(guided);
    requestAnimationFrame(() => (input.current ?? heading.current)?.focus());
  }

  function check(event) {
    event.preventDefault();
    if (composing.current || event.nativeEvent.isComposing) return;
    if (feedback === 'correct') advance('correct');
    else if (answer.trim())
      setFeedback(
        normalizeAnswerText(answer) === normalizeAnswerText(pair[0])
          ? 'correct'
          : 'retry'
      );
  }

  const comparison =
    feedback === 'retry' ? diffAnswerWords(answer.slice(0, 400), pair[0]) : [];
  return (
    <div
      className="trial-notebook"
      id="try-demo"
    >
      {guided ? (
        <SkillArt kind="Train" />
      ) : (
        <span
          className="notebook-clip"
          aria-hidden="true"
        >
          ♧
        </span>
      )}
      <div className="trial-heading">
        <span>⌨</span>
        <div>
          <strong>
            {guided ? 'Học thử · Một chuyến tàu' : 'Bắt đầu thôi.'}
          </strong>
          <small>
            {guided
              ? 'Nghe mẫu hoặc nhìn nghĩa rồi gõ.'
              : 'Gõ câu tiếng Anh tương ứng.'}
          </small>
        </div>
        <span className="trial-count">
          {Math.min(outcomes.length + 1, list.length)}/{list.length}
        </span>
      </div>
      <div className="trial-progress">
        <i
          style={{
            width:
              ((outcomes.length + Number(feedback === 'correct')) /
                list.length) *
                100 +
              '%',
          }}
        />
      </div>
      {complete ? (
        <>
          <div className="trial-paper trial-end">
            <SkillArt kind="Progress" />
            <h2
              ref={heading}
              tabIndex={-1}
            >
              Tổng kết bài học thử
            </h2>
            <p>
              {outcomes.filter(x => x === 'correct').length} đúng ·{' '}
              {outcomes.filter(x => x === 'incorrect').length} sai ·{' '}
              {outcomes.filter(x => x === 'skipped').length} bỏ qua
            </p>
          </div>
          <div className="trial-actions">
            <button
              type="button"
              onClick={() => {
                setOutcomes([]);
                show(guided);
                requestAnimationFrame(() => input.current?.focus());
              }}
            >
              Chơi lại
            </button>
            <button
              type="button"
              className="trial-submit"
              onClick={() => open('register')}
            >
              Đăng ký học tiếp →
            </button>
          </div>
        </>
      ) : (
        <form
          key={outcomes.length}
          onSubmit={check}
        >
          {guided && (
            <audio
              ref={player}
              preload="none"
              src={'/media/trial/train-' + (outcomes.length + 1) + '.mp3'}
            />
          )}
          <div className="trial-paper">
            <span className="trial-language">
              {pair[2] && pair[2] + ' · '}VI → EN
            </span>
            {guided && (
              <>
                <button
                  type="button"
                  className="trial-toggle"
                  aria-keyshortcuts="F4"
                  aria-expanded={sample}
                  onClick={() => {
                    show(!sample);
                    input.current?.focus();
                  }}
                >
                  {sample ? 'Ẩn câu mẫu' : 'Xem câu mẫu'}{' '}
                  <kbd aria-hidden="true">F4</kbd>
                </button>
                {sample && (
                  <WordGuide
                    key={outcomes.length}
                    phrase={pair[0]}
                    answer={answer}
                  />
                )}
              </>
            )}
            <h2>{pair[1]}</h2>
            <InkInput
              fieldRef={input}
              sample={guided && sample ? pair[0] : null}
              aria-label="Nhập câu tiếng Anh"
              placeholder={
                guided
                  ? 'Gõ tiếng Anh rồi nhấn Enter'
                  : 'Gõ câu trả lời tại đây…'
              }
              onKeyDown={e => {
                if (e.key === 'Enter' && e.repeat) {
                  e.preventDefault();
                  return;
                }
                if (
                  !guided ||
                  e.nativeEvent.isComposing ||
                  composing.current ||
                  e.repeat
                )
                  return;
                if (e.key === 'F2') {
                  e.preventDefault();
                  listen();
                }
                if (e.key === 'F4') {
                  e.preventDefault();
                  show(!sample);
                }
              }}
              onCompositionStart={() => {
                composing.current = true;
              }}
              onCompositionEnd={() => {
                composing.current = false;
              }}
              value={answer}
              maxLength={400}
              readOnly={feedback === 'correct'}
              onChange={event => {
                setAnswer(event.target.value);
                setFeedback('');
              }}
            />
            {soundError && (
              <small role="alert">
                Không phát được âm mẫu. Bạn vẫn có thể xem câu mẫu.
              </small>
            )}
            <div
              data-feedback={feedback}
              className="trial-feedback"
              aria-live="polite"
            >
              {feedback === 'correct' ? (
                <strong>
                  <FeedbackMark /> Chính xác! {pair[0]}
                </strong>
              ) : feedback === 'retry' ? (
                <span className="try-again">
                  <FeedbackMark correct={false} /> Chưa đúng. Sửa lại rồi nhấn
                  Enter.
                </span>
              ) : (
                <span>Học thử không cần tài khoản</span>
              )}
              {comparison.length > 0 && (
                <div
                  className="study-diff"
                  aria-label="Đối chiếu câu trả lời"
                >
                  {comparison.map((token, index) => {
                    const neighbor =
                      token.kind === 'missing'
                        ? comparison[index + 1]
                        : comparison[index - 1];
                    const replacement =
                      token.kind !== 'same' &&
                      neighbor?.kind ===
                        (token.kind === 'missing' ? 'extra' : 'missing');
                    const label =
                      token.kind === 'same'
                        ? 'Đúng'
                        : token.kind === 'missing'
                          ? 'Thiếu'
                          : replacement
                            ? 'Sai'
                            : 'Thừa';
                    const concealed = token.kind === 'missing';
                    return (
                      <span
                        key={index}
                        className={token.kind}
                        aria-label={
                          concealed ? 'Thiếu một từ' : label + ' ' + token.text
                        }
                      >
                        {concealed ? 'Thiếu ▪' : label + ' · ' + token.text}
                      </span>
                    );
                  })}
                </div>
              )}
              {hint && feedback !== 'correct' && (
                <p>
                  Gợi ý · {pair[0].split(/\s+/).length} từ, bắt đầu bằng “
                  {pair[0][0]}…”
                </p>
              )}
            </div>
          </div>
          <div className="trial-actions">
            {guided && (
              <button
                type="button"
                aria-keyshortcuts="F2"
                onClick={listen}
              >
                Nghe mẫu <kbd>F2</kbd>
              </button>
            )}
            <button
              type="button"
              aria-pressed={hint}
              disabled={feedback === 'correct'}
              onClick={() => {
                setHint(!hint);
                input.current?.focus();
              }}
            >
              Gợi ý
            </button>
            <button
              type="button"
              disabled={feedback === 'correct'}
              onClick={() => advance('skipped')}
              hidden={feedback === 'retry'}
            >
              Bỏ qua
            </button>
            {feedback === 'retry' && (
              <button
                type="button"
                onClick={() => advance('incorrect')}
              >
                Câu tiếp
              </button>
            )}
            <button
              className="trial-submit"
              type="submit"
              disabled={!answer.trim()}
            >
              {feedback === 'correct'
                ? outcomes.length === list.length - 1
                  ? 'Xem tổng kết →'
                  : 'Câu tiếp →'
                : 'Kiểm tra ↵'}
            </button>
          </div>
        </form>
      )}
    </div>
  );
}
function Preview({ id, c }) {
  switch (id) {
    case 'go-cau':
      return (
        <div className="preview-paper">
          <small>LUYỆN PHẢN XẠ</small>
          <h3>{c.sentences[0]?.[1] || 'Xin chào!'}</h3>
          <div className="preview-input">I _ _ _ _ _</div>
          <span className="pill">Gõ lại câu · Nhận phản hồi</span>
        </div>
      );
    case 'tu-vung':
      return (
        <div className="preview-paper">
          <small>FLASHCARD</small>
          <h2>{c.words[0]?.en || 'hello'}</h2>
          <p>{c.words[0]?.ipa}</p>
          <hr />
          <h3>{c.words[0]?.vi}</h3>
          <div className="preview-ratings">
            <span>Ôn lại</span>
            <span>Đã nhớ</span>
          </div>
        </div>
      );
    case 'ngu-phap':
      return (
        <div className="preview-paper">
          <small>GRAMMAR · A1</small>
          <h3>{c.grammar[0]}</h3>
          <p>
            I <mark>am</mark> · You <mark>are</mark> · She <mark>is</mark>
          </p>
          <p>She ___ my friend.</p>
          <div className="preview-ratings">
            <span>am</span>
            <span>is ✓</span>
            <span>are</span>
          </div>
        </div>
      );
    case 'tu-dien':
      return (
        <div className="preview-paper">
          <div className="preview-input">⌕ apple</div>
          <h2>
            apple <small>/ˈæpəl/</small>
          </h2>
          <p>quả táo</p>
          <small>I eat an apple every day.</small>
        </div>
      );
    case 'phat-am':
      return (
        <div className="preview-paper phoneme-preview">
          <div>iː</div>
          <section>
            <h3>sheep</h3>
            <small>Nghe âm dài</small>
            <h3>ship</h3>
            <small>Phân biệt âm ngắn</small>
          </section>
        </div>
      );
    case 'luyen-dich-thuat':
      return (
        <div className="preview-paper">
          <small>BÀI ĐỌC SONG NGỮ</small>
          <h3>{c.articles[0]?.[0]}</h3>
          <p>{c.articles[0]?.[1]?.split('\n')[0]}</p>
          <p>{c.articles[0]?.[2]?.split('\n')[0]}</p>
        </div>
      );
    case 'video':
      return (
        <div className="preview-paper">
          <video
            controls
            preload="metadata"
            src="/media/greetings.mp4"
            aria-label="Video tiếng Anh mẫu"
          >
            <track
              kind="captions"
              src="/media/greetings-en.vtt"
              srcLang="en"
              label="English"
              default
            />
            <track
              kind="subtitles"
              src="/media/greetings-vi.vtt"
              srcLang="vi"
              label="Tiếng Việt"
            />
          </video>
          <small>English greetings · Phụ đề song ngữ</small>
        </div>
      );
    case 'lo-trinh':
      return (
        <div className="preview-paper">
          <small>LỘ TRÌNH CEFR</small>
          <div className="preview-levels">
            {['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map((l, i) => (
              <span
                key={l}
                style={{ transform: `translateY(${-i * 9}px)` }}
              >
                {l}
              </span>
            ))}
          </div>
          <p>Chọn trình độ và học từng bước.</p>
        </div>
      );
    default:
      return (
        <div className="preview-paper">
          <small>HỌC CÙNG GIÁO VIÊN</small>
          <h3>👩🏻‍🏫 Ms. Linh</h3>
          <p>Khóa học và bài tập được giao</p>
        </div>
      );
  }
}
export default function LandingPage({
  open,
  discovery = false,
  catalog = /** @type {{id:string,title:string,level:string,teacherName?:string}[]} */ ([]),
  catalogCount,
  catalogLoading,
  announcement = '',
  catalogError = '',
  retryCatalog,
}) {
  const c = contentDefault,
    site = {
      ...c.site,
      announcement,
      ...(discovery
        ? {
            footer: '© EStudy',
            faq: [
              [
                'Tôi nên bắt đầu từ đâu?',
                'Đăng ký và xác thực email. Chọn trình độ hiện tại, mục tiêu và thời gian học mỗi ngày để nhận lịch học.',
              ],
              [
                'EStudy lưu những gì?',
                'Máy chủ lưu kết quả đã nộp. Phần đang gõ và bản ghi âm luyện nói chỉ ở trên thiết bị của bạn.',
              ],
            ],
          }
        : {}),
    };
  const visible = c.modules.filter(m => !m.hidden && m.id !== 'tu-dien');
  const [selected, S] = useState('go-cau');
  const m = visible.find(x => x.id === selected) || visible[0];
  const published = catalog;
  const scroll = id =>
    document.getElementById(id)?.scrollIntoView({
      behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches
        ? 'instant'
        : 'smooth',
      block: 'start',
    });
  const startTrial = () => {
    scroll('try-demo');
    document.querySelector('#try-demo input')?.focus({ preventScroll: true });
  };
  useEffect(() => {
    if (!discovery) return;
    function handleEnter(e) {
      if (
        !e.repeat &&
        e.key === 'Enter' &&
        !e.isComposing &&
        !e.defaultPrevented &&
        !document.querySelector('dialog[open]') &&
        e.target === document.body &&
        window.scrollY < 200
      ) {
        e.preventDefault();
        startTrial();
      }
    }
    document.addEventListener('keydown', handleEnter);
    return () => document.removeEventListener('keydown', handleEnter);
  }, [discovery]);
  return (
    <div className="estudy-landing">
      <header className="landing51-header">
        <button
          className="landing-brand-button"
          onClick={() => window.scrollTo({ top: 0, behavior: 'smooth' })}
          aria-label="EStudy — về đầu trang"
        >
          <Brand />
        </button>
        <nav>
          <button onClick={() => scroll('features')}>Tính năng</button>
          <button onClick={() => scroll('faq')}>Câu hỏi thường gặp</button>
          <button
            className="land-outline"
            onClick={() => open('login')}
          >
            Đăng nhập
          </button>
          <button
            className="land-dark"
            onClick={() => open('register')}
          >
            Đăng ký
          </button>
        </nav>
      </header>
      {site.announcement && (
        <div className="site-announcement">{site.announcement}</div>
      )}
      <main className="landing51-main">
        <section className="landing51-hero">
          <div className="hero-copy">
            <span className="landing-kicker">✦ {site.eyebrow}</span>
            <h1>
              {site.headline === 'Học tiếng Anh cùng EStudy' ? (
                <>
                  Học tiếng Anh
                  <br />
                  hiệu quả <br />
                  cùng <span className="highlight-estudy">EStudy.</span>
                </>
              ) : (
                site.headline
              )}
            </h1>
            <p>
              {discovery
                ? 'Bắt đầu với một từ, ghép thành cụm rồi gõ cả câu. Chọn từng từ trong bài thử để xem cách đọc và cách dùng.'
                : site.intro}
            </p>
            <div className="landing-actions">
              <button
                className="land-dark"
                onClick={() => open('register')}
              >
                {site.cta}
              </button>
              <button
                className="land-outline"
                onClick={startTrial}
              >
                ▷ Chơi thử ngay
              </button>
            </div>
            <small>Không cần tài khoản để thử bài gõ câu.</small>
            {discovery && (
              <p className="discover">
                <a href="#/khoa-hoc">Tìm lớp</a> ·{' '}
                <a href="#/giao-vien">Giảng viên</a> ·{' '}
                <a href="#/dictionary">Từ điển</a>
              </p>
            )}
          </div>
          <Trial
            sentences={discovery ? trialSteps : c.sentences.slice(0, 5)}
            open={open}
          />
        </section>
        <div className="landing-inventory">
          <b>Có sẵn trong kho mẫu.</b>
          {[
            [c.sentences.length, 'câu luyện gõ', '⌨️'],
            [c.words.length, 'từ vựng', '📒'],
            [c.grammar.length, 'chủ đề ngữ pháp', '📝'],
            [catalogCount, 'khóa học', '📚'],
          ]
            .filter(([n]) => n != null)
            .map(([n, label, icon]) => (
              <div key={label}>
                <span>{icon}</span>
                <div>
                  <strong>{n}</strong>
                  <small>{label}</small>
                </div>
              </div>
            ))}
        </div>
        <section
          id="features"
          className="landing-section"
        >
          <div className="landing-section-title">
            <div>
              <span className="landing-kicker">● HỌC TẬP</span>
              <h2>Hôm nay bạn muốn luyện gì?</h2>
            </div>
            <p>
              Chọn kỹ năng bạn muốn cải thiện, từ ghi nhớ từ mới đến luyện nghe,
              đọc và học cùng giáo viên.
            </p>
          </div>
          {m && (
            <div className="feature-notebook">
              <div
                key={m.id}
                className={'feature-preview ' + m.color}
              >
                <div>
                  <SkillArt kind={skillByRoute[m.id] ?? 'Teacher'} />
                  <h2>{m.short || m.name}</h2>
                  <p>{m.desc}</p>
                  <small className="pill">{m.count}</small>
                  <button
                    className="land-dark"
                    onClick={() => open('register')}
                  >
                    Bắt đầu học →
                  </button>
                </div>
                <Preview
                  key={m.id}
                  id={m.id}
                  c={c}
                />
              </div>
              <div
                className="feature-tabs"
                role="tablist"
                aria-label="Kỹ năng"
              >
                {visible.map(x => (
                  <button
                    role="tab"
                    aria-selected={x.id === m.id}
                    key={x.id}
                    className={x.color + (x.id === m.id ? ' current' : '')}
                    onClick={() => S(x.id)}
                  >
                    {x.icon} {x.short || x.name}
                  </button>
                ))}
              </div>
            </div>
          )}
        </section>
        <section className="landing-section">
          <span className="landing-kicker">● PHƯƠNG PHÁP</span>
          <h2>Vì sao gõ lại từng câu giúp nhớ lâu?</h2>
          <div className="learning-methods">
            <div>
              {[
                [
                  '⌨️',
                  'Gõ buộc não tái tạo',
                  'Tự nhớ và gõ thay vì chỉ đọc lại, giúp bạn luyện khả năng truy xuất kiến thức.',
                  'yellow',
                ],
                [
                  '📝',
                  'Học một cách đầy đủ và logic',
                  'Gắn từ vào câu có ngữ cảnh, nhận phản hồi và sửa lỗi ngay.',
                  'mint',
                ],
                [
                  '📒',
                  'Ôn lại đúng lúc',
                  'Lặp lại từ khó theo lịch ôn để duy trì ghi nhớ.',
                  'pink',
                ],
              ].map(([icon, title, desc, color]) => (
                <article
                  className={color}
                  key={title}
                >
                  <span>{icon}</span>
                  <div>
                    <h3>{title}</h3>
                    <p>{desc}</p>
                  </div>
                </article>
              ))}
            </div>
            <figure className="memory-figure">
              <h3>Ghi nhớ và ôn tập</h3>
              <small>Biểu đồ khái niệm minh họa</small>
              <svg
                viewBox="0 0 400 190"
                role="img"
                aria-label="Đường ghi nhớ giảm theo thời gian và tăng sau mỗi lần ôn tập"
              >
                <path
                  d="M32 15V160H380"
                  stroke="#9ca3af"
                  fill="none"
                />
                <path
                  d="M32 28 Q90 120 160 142 T380 154"
                  fill="none"
                  stroke="#a0aaa2"
                  strokeWidth="2"
                  strokeDasharray="5 5"
                />
                <path
                  d="M32 28 L85 98 L85 39 L144 92 L144 30 L210 78 L210 23 L280 67 L280 16 L375 46"
                  fill="none"
                  stroke="#477e62"
                  strokeWidth="3"
                />
                <text
                  x="34"
                  y="180"
                  fontSize="12"
                >
                  Thời gian →
                </text>
              </svg>
              <figcaption>
                Đường minh họa, không phải kết quả đo của EStudy.
              </figcaption>
            </figure>
          </div>
        </section>
        <section className="landing-section">
          <span className="landing-kicker">● CÂU MẪU</span>
          <h2>Câu thật từ kho, mỗi câu là một bài.</h2>
          <div className="sentence-strip">
            {c.sentences.map(([en, vi], i) => (
              <article key={i}>
                <small>CÂU MẪU</small>
                <strong>{en}</strong>
                <p>{vi}</p>
              </article>
            ))}
          </div>
        </section>
        <section
          className="landing-section"
          id="courses"
        >
          <div className="landing-courses-heading">
            <div>
              <h2>Khóa học trực tuyến</h2>
              <p>Tìm khóa học theo trình độ, kỹ năng và giảng viên.</p>
            </div>
            <a
              className="land-dark"
              href="#/khoa-hoc"
            >
              Xem danh mục <span aria-hidden="true">→</span>
            </a>
          </div>
          {catalogError && (
            <p role="alert">
              {catalogError}{' '}
              <button
                type="button"
                className="land-outline"
                onClick={retryCatalog}
              >
                Thử lại
              </button>
            </p>
          )}
          {catalogLoading && catalogCount == null && !catalogError && (
            <p role="status">Đang tải khóa học…</p>
          )}
          {catalogCount === 0 && !catalogError && (
            <p>Chưa có khóa học xuất bản.</p>
          )}
          <div className="public-course-grid">
            {published.map(course => (
              <article key={course.id}>
                <span className="pill">{course.level} · EStudy</span>
                <h3>{course.title}</h3>
                {course.teacherName && <p>{course.teacherName}</p>}
                <button
                  className="land-outline"
                  onClick={() => {
                    location.hash = '/khoa-hoc/' + course.id;
                  }}
                >
                  Xem khóa học →
                </button>
              </article>
            ))}
          </div>
        </section>
        <section
          id="faq"
          className="landing-section"
        >
          <span className="landing-kicker">● GIẢI ĐÁP</span>
          <h2>Câu hỏi thường gặp.</h2>
          <div className="faq-grid">
            {site.faq.map(([q, a]) => (
              <details key={q}>
                <summary>{q}</summary>
                <p>{a}</p>
              </details>
            ))}
            <details>
              <summary>Khóa học trực tuyến diễn ra như thế nào?</summary>
              <p>
                Học viên ghi danh để xem bài giảng, luyện trắc nghiệm và theo
                dõi tiến độ trong khóa.
              </p>
            </details>
          </div>
        </section>
        <section className="landing-end">
          <Brand />
          <h2>Bắt đầu từ một câu tiếng Anh.</h2>
          <button
            className="land-dark"
            onClick={() => open('register')}
          >
            Bắt đầu học →
          </button>
        </section>
      </main>
      <footer className="landing51-footer">
        <span>{site.footer}</span>
        <a href="/admin">Quản trị</a>
        <button onClick={() => open('login')}>Đăng nhập</button>
      </footer>
    </div>
  );
}
