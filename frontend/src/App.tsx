import React from 'react';
import { HashRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider, useAuth } from './auth/AuthContext';
import { LoginPage } from './pages/auth/LoginPage';
import { RegisterPage } from './pages/auth/RegisterPage';
import { VerifyPage } from './pages/auth/VerifyPage';
import { ForgotPage } from './pages/auth/ForgotPage';
import { ResetPage } from './pages/auth/ResetPage';
import { SECTIONS } from './sections';
import { FeedPage } from './pages/sections/FeedPage';
import { ChatPage } from './pages/sections/ChatPage';
import { KitchenPage } from './pages/sections/KitchenPage';
import { MemoriesPage } from './pages/sections/MemoriesPage';
import { TreePage } from './pages/sections/TreePage';
import { CalendarPage } from './pages/sections/CalendarPage';
import { NumbersPage } from './pages/sections/NumbersPage';
import { TrustPage } from './pages/sections/TrustPage';
import { MapPage } from './pages/sections/MapPage';
import { MarketPage } from './pages/sections/MarketPage';
import { BookPage } from './pages/sections/BookPage';
import { AdminPage } from './pages/sections/AdminPage';
import { ProfilePage } from './pages/ProfilePage';

const PAGES = {
  feed: FeedPage,
  kitchen: KitchenPage,
  memories: MemoriesPage,
  chat: ChatPage,
  tree: TreePage,
  calendar: CalendarPage,
  numbers: NumbersPage,
  trust: TrustPage,
  map: MapPage,
  market: MarketPage,
  book: BookPage,
  admin: AdminPage,
} as const;

function Splash() {
  return (
    <div className="desk">
      <div className="small hand" style={{ fontSize: 20 }}>بنفتح الدفتر…</div>
    </div>
  );
}

function Protected({ children }: { children: React.ReactNode }) {
  const { member, loading } = useAuth();
  if (loading) return <Splash />;
  if (!member) return <Navigate to="/login" replace />;
  return <>{children}</>;
}

/** The admin's own page: everyone else is sent back to the notebook, the route never renders. */
function AdminOnly({ children }: { children: React.ReactNode }) {
  const { member } = useAuth();
  if (member?.role !== 'Admin') return <Navigate to="/" replace />;
  return <>{children}</>;
}

function PublicOnly({ children }: { children: React.ReactNode }) {
  const { member, loading } = useAuth();
  if (loading) return <Splash />;
  if (member) return <Navigate to="/" replace />;
  return <>{children}</>;
}

/** If a section throws, say so on paper instead of leaving a blank page. */
class PageBoundary extends React.Component<{ children: React.ReactNode }, { message: string | null }> {
  state = { message: null as string | null };
  static getDerivedStateFromError(error: unknown) {
    return { message: error instanceof Error ? error.message : String(error) };
  }
  render() {
    if (this.state.message) {
      return (
        <div className="desk">
          <div className="card" style={{ maxWidth: 620, margin: '80px auto', padding: 24 }}>
            <div className="hand" style={{ fontSize: 22 }}>الصفحة دي وقعت</div>
            <div className="small" style={{ marginTop: 8 }}>حصل خطأ وإحنا بنعرض القسم. جرّب تحديث الصفحة.</div>
            <div className="tiny" style={{ marginTop: 10, direction: 'ltr', textAlign: 'left' }}>{this.state.message}</div>
          </div>
        </div>
      );
    }
    return this.props.children;
  }
}

export function App() {
  return (
    <HashRouter>
      <AuthProvider>
        <PageBoundary>
        <Routes>
          <Route path="/login" element={<PublicOnly><LoginPage /></PublicOnly>} />
          <Route path="/register" element={<PublicOnly><RegisterPage /></PublicOnly>} />
          <Route path="/verify" element={<VerifyPage />} />
          <Route path="/forgot" element={<PublicOnly><ForgotPage /></PublicOnly>} />
          <Route path="/reset" element={<ResetPage />} />

          {SECTIONS.map((section) => {
            const Page = PAGES[section.key];
            return (
              <Route
                key={section.key}
                path={section.path}
                element={<Protected>{section.adminOnly ? <AdminOnly><Page /></AdminOnly> : <Page />}</Protected>}
              />
            );
          })}

          <Route path="/profile" element={<Protected><ProfilePage /></Protected>} />

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
        </PageBoundary>
      </AuthProvider>
    </HashRouter>
  );
}
