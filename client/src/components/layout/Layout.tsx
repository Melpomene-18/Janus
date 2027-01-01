import { Link, Outlet } from 'react-router-dom';
import Github from '../../assets/GitHub_Invertocat_Black.svg';

export default function Layout() {
    return (
        <div className="min-h-screen flex flex-col bg-stone-50 text-stone-900">
            <header className="sticky top-0 z-10 bg-white/80 backdrop-blur-md border-b border-stone-200">
                <div className="max-w-3xl mx-auto px-4 h-16 flex items-center justify-between">
                    <Link to="/" className="flex items-center gap-2.5 group">
                        <div className="w-8 h-8 rounded-lg bg-slate-900 flex items-center justify-center group-hover:bg-orange-600 transition-colors">
                            <svg
                                className="w-4 h-4 text-orange-500 group-hover:text-white"
                                viewBox="0 0 24 24"
                                fill="none"
                                stroke="currentColor"
                                strokeWidth="2.5"
                                strokeLinecap="round"
                                strokeLinejoin="round"
                            >
                                <path d="M5 21V11a7 7 0 0 1 14 0v10" />
                                <path d="M12 11v10" />
                            </svg>
                        </div>
                        <span className="font-bold text-lg text-stone-900">
                            Janus RSVP
                        </span>
                    </Link>

                    <nav className="flex gap-2">
                        <Link 
                            to="/"
                            className="text-sm font-medium px-3.5 py-2 text-stone-700 hover:text-orange-700 transition"
                        >
                            + New Event
                        </Link>
                        <Link 
                            to="/me"
                            className="text-sm font-medium px-3.5 py-2 text-stone-700 hover:text-orange-700 transition"
                        >
                            My RSVPs
                        </Link>
                    </nav>
                
                </div>
            </header>
            
            <main className="flex-1 py-10 px-4">
                <Outlet />
            </main>

            <footer className="flex flex-col items-center gap-2 py-6 px-4 border-t border-stone-200/60 text center text-xs text-stone-400">
                <a
                href="https://github.com/Melpomene-18/Janus"
                target="_blank"
                rel="noopener noreferrer"
                aria-label="Janus GitHub Repository"
            >
                <img src={Github} className="h-7 opacity-80 hover:opacity-100" alt="GitHub" />
            </a>
            <p className="max-w-md text-xs text-center text-stone-400">
                Janus is an independent student project, built by Kane Harlowe, with the intent of enabling straightforward RSVP forms.
            </p>
            </footer>
        </div>
    );
}