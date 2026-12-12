export function LearnerPanel({
  title,
  children,
  color = 'cream',
  extra,
  tour,
}) {
  return (
    <section
      data-tour={tour}
      className={'panel ' + color}
    >
      <div className="section-head">
        <h2>{title}</h2>
        {extra}
      </div>
      {children}
    </section>
  );
}
