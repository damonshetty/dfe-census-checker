import { Routes } from '@angular/router';
import { CheckerPage } from './checker/checker-page';
import { AccessibilityPage } from './pages/accessibility-page';
import { NotFoundPage } from './pages/not-found-page';
import { PrivacyPage } from './pages/privacy-page';

export const routes: Routes = [
  { path: '', component: CheckerPage, title: 'Check a school census file (demo)' },
  { path: 'privacy', component: PrivacyPage, title: 'Privacy – Check a school census file (demo)' },
  { path: 'accessibility', component: AccessibilityPage, title: 'Accessibility statement – Check a school census file (demo)' },
  { path: '**', component: NotFoundPage, title: 'Page not found – Check a school census file (demo)' },
];
