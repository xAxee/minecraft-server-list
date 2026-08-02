import { Component } from '@angular/core';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';

@Component({
  selector: 'app-home',
  imports: [CardModule, TagModule],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {}
