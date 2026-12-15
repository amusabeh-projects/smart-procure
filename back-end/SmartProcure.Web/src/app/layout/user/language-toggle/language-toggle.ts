import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { LanguageService } from '../../../shared/services/language.service';

/** Switches between English and Arabic; the label is the other language, in that language. */
@Component({
  selector: 'app-language-toggle',
  standalone: true,
  imports: [MatButtonModule, MatIconModule],
  templateUrl: './language-toggle.html',
  styleUrl: './language-toggle.css'
})
export class LanguageToggle {
  constructor(public language: LanguageService) {}
}
