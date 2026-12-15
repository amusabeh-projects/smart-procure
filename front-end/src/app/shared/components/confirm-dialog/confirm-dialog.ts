import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TranslatePipe } from '../../../pipes/translate.pipe';

export interface ConfirmData {
  title: string;
  message: string;
  confirm: string;
  /** Translation parameters for the three keys above. */
  params?: Record<string, unknown>;
  /** Shows a text box (comment or reason); the dialog then closes with { reason }. */
  withReason?: boolean;
  reasonRequired?: boolean;
}

export interface ConfirmResult {
  reason: string;
}

/**
 * "Are you sure?" for actions that change someone else's work. Keys are translation keys.
 * Open with MatDialog: dialog.open(ConfirmDialog, { data }).afterClosed() → ConfirmResult, or undefined when cancelled.
 */
@Component({
  selector: 'app-confirm-dialog',
  imports: [FormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, TranslatePipe],
  templateUrl: './confirm-dialog.html',
  styleUrl: './confirm-dialog.css',
})
export class ConfirmDialog {
  protected readonly data = inject<ConfirmData>(MAT_DIALOG_DATA);
  protected reason = '';
}
