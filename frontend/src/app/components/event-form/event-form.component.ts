import { Component, EventEmitter, Output, ChangeDetectionStrategy, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CreateEventRequest } from '../../models/event.model';

@Component({
  selector: 'app-event-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './event-form.component.html',
  styleUrl: './event-form.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class EventFormComponent {
  @Output() submitEvent = new EventEmitter<CreateEventRequest>();
  
  eventForm: FormGroup;
  eventTypes = ['PageView', 'Click', 'Purchase'];
  isSubmitting = false;
  successMessage = '';
  errorMessage = '';

  constructor(
    private fb: FormBuilder,
    private cdr: ChangeDetectorRef
  ) {
    this.eventForm = this.fb.group({
      userId: ['', [Validators.required, Validators.maxLength(256)]],
      type: ['Click', Validators.required],
      description: ['', [Validators.required, Validators.maxLength(1024)]]
    });
  }

  onSubmit(): void {
    if (this.eventForm.valid && !this.isSubmitting) {
      this.isSubmitting = true;
      this.successMessage = '';
      this.errorMessage = '';
      this.cdr.markForCheck();

      const request: CreateEventRequest = {
        userId: this.eventForm.value.userId,
        type: this.eventForm.value.type,
        description: this.eventForm.value.description
      };

      this.submitEvent.emit(request);
    }
  }

  /**
   * Called by parent component to indicate submission result.
   */
  onSubmitSuccess(correlationId: string): void {
    this.isSubmitting = false;
    this.successMessage = `Event queued successfully! Correlation ID: ${correlationId}`;
    this.eventForm.reset({ type: 'Click' });
    this.cdr.markForCheck();
    
    // Clear success message after 5 seconds
    setTimeout(() => {
      this.successMessage = '';
      this.cdr.markForCheck();
    }, 5000);
  }

  onSubmitError(error: string): void {
    this.isSubmitting = false;
    this.errorMessage = error;
    this.cdr.markForCheck();
    
    // Clear error message after 5 seconds
    setTimeout(() => {
      this.errorMessage = '';
      this.cdr.markForCheck();
    }, 5000);
  }

  get userId() { return this.eventForm.get('userId'); }
  get type() { return this.eventForm.get('type'); }
  get description() { return this.eventForm.get('description'); }
}
