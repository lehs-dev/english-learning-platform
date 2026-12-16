/** @param {{title:import('react').ReactNode,extra?:import('react').ReactNode,children:import('react').ReactNode}} props */
export function Card({ title, extra, children }) {
  return (
    <section className="ws-card v6-card">
      <div className="v6-card-title">
        <h2>{title}</h2>
        {extra}
      </div>
      {children}
    </section>
  );
}
