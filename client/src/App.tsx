import { BrowserRouter, Routes, Route } from 'react-router-dom';
import Layout from './components/layout/Layout';
import CreateEventPage from './pages/CreateEventPage';
import EventPage from './pages/EventPage';
import ManageEventPage from './pages/ManageEventPage';
import MyRsvpsPage from './pages/MyRsvpsPage';

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route path="/" element={<CreateEventPage />} />
          <Route path="/e/:id" element={<EventPage />} />
          <Route path="/e/:id/manage" element={<ManageEventPage />} />
          <Route path="/me" element={<MyRsvpsPage />} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}