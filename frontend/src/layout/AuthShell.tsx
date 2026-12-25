import type { ReactNode } from "react";

export function AuthShell({
  title,
  description,
  children,
  footer,
}: {
  title: string;
  description: string;
  children: ReactNode;
  footer?: ReactNode;
}) {
  return (
    <div className="desk">
      <div className="notebook">
        <section className="cover">
          <div className="kick">بيت الجد عبد الحفيظ</div>
          <h1>دفتر العيلة</h1>
          <div className="sub">عيلة عبد الحفيظ</div>
          <div className="plate">«كل حكاياتنا محفوظة في مكان واحد»</div>
        </section>
        <div className="spine" aria-hidden="true" />
        <section className="page">
          <h1 className="sec-title">{title}</h1>
          <p className="sec-sub">{description}</p>
          <div style={{ marginTop: 22 }}>{children}</div>
          {footer && <div style={{ marginTop: 22 }}>{footer}</div>}
        </section>
      </div>
    </div>
  );
}
