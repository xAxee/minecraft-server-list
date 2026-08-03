import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'servers',
  },
  {
    path: 'servers',
    loadComponent: () =>
      import('./servers/servers-list/servers-list').then((module) => module.ServersList),
    title: 'Serwery Minecraft',
  },
  {
    path: 'servers/add',
    loadComponent: () =>
      import('./servers/server-add/server-add').then((module) => module.ServerAdd),
    title: 'Dodaj serwer Minecraft',
  },
  {
    path: '**',
    redirectTo: 'servers',
  },
];
