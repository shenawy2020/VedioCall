import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AppComponent } from './app.component';

const routes: Routes = [
  {
    path: 'join',
    component: AppComponent
  },
  {
    path: '',
    redirectTo: '/join',
    pathMatch: 'full'
  },
  {
    path: '**',
    redirectTo: '/join'
  }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule { }
