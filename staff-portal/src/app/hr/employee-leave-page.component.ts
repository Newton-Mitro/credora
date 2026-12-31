import { FormsModule, NgForm } from '@angular/forms';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { finalize, forkJoin, of } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { CheckboxFieldComponent } from '../shared/forms/checkbox-field.component';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import {
  EmployeeLeaveBalance,
  EmployeeLeaveCalendar,
  EmployeeLeaveOption,
  EmployeeLeaveRequest,
  EmployeeLeaveType,
  EmployeeTeamLeaveCalendarEntry,
  HrApiService,
} from './hr-api.service';

type LeaveTab = 'requests' | 'team' | 'types' | 'calendar';
type TeamCalendarDay = {
  date: string;
  dayNumber: number;
  isCurrentMonth: boolean;
  entries: EmployeeTeamLeaveCalendarEntry[];
};

@Component({
  selector: 'app-employee-leave-page',
  imports: [
    FormsModule,
    CheckboxFieldComponent,
    SelectFieldComponent,
    TextFieldComponent,
    TextareaFieldComponent,
  ],
  templateUrl: './employee-leave-page.component.html',
})
export class EmployeeLeavePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(HrApiService);

  protected readonly activeTab = signal<LeaveTab>('requests');
  protected readonly leaveTypes = signal<EmployeeLeaveType[]>([]);
  protected readonly employees = signal<EmployeeLeaveOption[]>([]);
  protected readonly requests = signal<EmployeeLeaveRequest[]>([]);
  protected readonly teamCalendarEntries = signal<EmployeeTeamLeaveCalendarEntry[]>([]);
  protected readonly balances = signal<EmployeeLeaveBalance[]>([]);
  protected readonly calendar = signal<EmployeeLeaveCalendar>({ workingDaysMask: 31, holidays: [] });
  protected readonly calendarMonth = signal(
    new Date(new Date().getFullYear(), new Date().getMonth(), 1),
  );
  protected readonly selectedEmployeeId = signal('');
  protected readonly isLoading = signal(false);
  protected readonly isLoadingBalances = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly reviewNotes: Record<string, string> = {};
  protected readonly weekdays = [
    { label: 'Monday', index: 0 },
    { label: 'Tuesday', index: 1 },
    { label: 'Wednesday', index: 2 },
    { label: 'Thursday', index: 3 },
    { label: 'Friday', index: 4 },
    { label: 'Saturday', index: 5 },
    { label: 'Sunday', index: 6 },
  ];
  protected readonly calendarWeekdays = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
  protected readonly teamCalendarTitle = computed(() =>
    this.calendarMonth().toLocaleDateString(undefined, { month: 'long', year: 'numeric' }),
  );
  protected readonly teamCalendarDays = computed((): TeamCalendarDay[] => {
    const month = this.calendarMonth();
    const firstOfMonth = new Date(month.getFullYear(), month.getMonth(), 1);
    const firstDayOffset = (firstOfMonth.getDay() + 6) % 7;
    const gridStart = new Date(month.getFullYear(), month.getMonth(), 1 - firstDayOffset);
    const entries = this.teamCalendarEntries();
    return Array.from({ length: 42 }, (_, index) => {
      const date = new Date(gridStart.getFullYear(), gridStart.getMonth(), gridStart.getDate() + index);
      const dateKey = this.formatLocalDate(date);
      return {
        date: dateKey,
        dayNumber: date.getDate(),
        isCurrentMonth: date.getMonth() === month.getMonth(),
        entries: entries.filter(entry => entry.startDate <= dateKey && entry.endDate >= dateKey),
      };
    });
  });
  protected requestDraft = {
    employeeId: '',
    leaveTypeId: '',
    startDate: this.todayLocal(),
    endDate: this.todayLocal(),
    reason: '',
    dayPortion: 'full' as 'full' | 'half',
  };
  protected typeDraft = this.emptyTypeDraft();
  protected editingLeaveTypeId: string | null = null;
  protected holidayDraft = { date: this.todayLocal(), name: '' };

  protected readonly canRequest = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.leave.request'),
  );
  protected readonly canReadAll = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.leave.read') ||
    this.auth.hasActiveOrganizationPermission('hr.leave.manage') ||
    this.auth.hasActiveOrganizationPermission('hr.leave.approve'),
  );
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.leave.manage'),
  );
  protected readonly canApprove = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.leave.approve'),
  );
  protected readonly canSubmit = computed(() => this.canRequest() || this.canManage());
  protected readonly canAccess = computed(() => this.canSubmit() || this.canReadAll());
  protected readonly currentUserId = computed(() => this.auth.currentUser()?.id ?? '');
  protected readonly activeLeaveTypes = computed(() =>
    this.leaveTypes().filter((type) => type.isActive),
  );
  protected readonly employeeOptions = computed<SelectFieldOption[]>(() =>
    this.employees().map((employee) => ({
      value: employee.id,
      label: `${employee.employeeNumber} — ${employee.displayName}`,
    })),
  );
  protected readonly leaveTypeOptions = computed<SelectFieldOption[]>(() =>
    this.activeLeaveTypes().map((type) => ({ value: type.id, label: type.name })),
  );
  protected readonly leaveDayPortionOptions: SelectFieldOption[] = [
    { value: 'full', label: 'Full day(s)' },
    { value: 'half', label: 'Half-day (single date)' },
  ];

  constructor() {
    effect(() => {
      this.auth.activeOrganizationId();
      if (this.canAccess()) this.load();
      else {
        this.leaveTypes.set([]);
        this.employees.set([]);
        this.requests.set([]);
        this.balances.set([]);
      }
    });
  }

  protected selectEmployee(id: string): void {
    this.selectedEmployeeId.set(id);
    this.loadBalances(id);
  }

  protected changeTeamCalendarMonth(offset: number): void {
    const current = this.calendarMonth();
    this.calendarMonth.set(new Date(current.getFullYear(), current.getMonth() + offset, 1));
    this.loadTeamCalendar();
  }

  protected setRequestDayPortion(dayPortion: 'full' | 'half'): void {
    this.requestDraft.dayPortion = dayPortion;
    if (dayPortion === 'half') this.requestDraft.endDate = this.requestDraft.startDate;
  }

  protected setRequestStartDate(startDate: string): void {
    this.requestDraft.startDate = startDate;
    if (this.requestDraft.dayPortion === 'half') this.requestDraft.endDate = startDate;
  }

  protected toggleWorkingDay(index: number, checked: boolean): void {
    const current = this.calendar().workingDaysMask;
    const next = checked ? current | (1 << index) : current & ~(1 << index);
    if (next === 0) {
      this.error.set('Select at least one working day.');
      return;
    }
    this.calendar.update((value) => ({ ...value, workingDaysMask: next }));
    this.error.set(null);
  }

  protected saveCalendar(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.startSave();
    this.api.saveLeaveCalendar(this.calendar().workingDaysMask)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (calendar) => {
          this.calendar.set(calendar);
          this.success.set('Working days saved.');
        },
        error: (error) => this.error.set(this.describeError(error, 'Could not save the working calendar.')),
      });
  }

  protected saveLeaveType(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.startSave();
    const payload = { ...this.typeDraft };
    const save = this.editingLeaveTypeId
      ? this.api.updateLeaveType(this.editingLeaveTypeId, payload)
      : this.api.createLeaveType(payload);
    save.pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (leaveType) => {
        this.leaveTypes.update((types) => {
          const updated = types.filter((item) => item.id !== leaveType.id);
          return [...updated, leaveType].sort((a, b) => a.name.localeCompare(b.name));
        });
        this.resetTypeForm(form);
        this.success.set('Leave type saved.');
      },
      error: (error) => this.error.set(this.describeError(error, 'Could not save the leave type.')),
    });
  }

  protected editLeaveType(type: EmployeeLeaveType): void {
    this.editingLeaveTypeId = type.id;
    this.typeDraft = {
      code: type.code,
      name: type.name,
      isPaid: type.isPaid,
      tracksBalance: type.tracksBalance,
      annualEntitlementDays: type.annualEntitlementDays,
      carryoverCapDays: type.carryoverCapDays,
      isActive: type.isActive,
    };
  }

  protected setTracksBalance(tracksBalance: boolean): void {
    this.typeDraft.tracksBalance = tracksBalance;
    if (!tracksBalance) {
      this.typeDraft.annualEntitlementDays = 0;
      this.typeDraft.carryoverCapDays = 0;
    }
  }

  protected resetTypeForm(form?: NgForm): void {
    this.editingLeaveTypeId = null;
    this.typeDraft = this.emptyTypeDraft();
    form?.resetForm(this.typeDraft);
  }

  protected addHoliday(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.startSave();
    this.api.addLeaveHoliday(this.holidayDraft.date, this.holidayDraft.name.trim())
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (holiday) => {
          this.calendar.update((calendar) => ({
            ...calendar,
            holidays: [...calendar.holidays, holiday].sort((a, b) => a.date.localeCompare(b.date)),
          }));
          this.holidayDraft = { date: this.todayLocal(), name: '' };
          form.resetForm(this.holidayDraft);
          this.success.set('Holiday added.');
        },
        error: (error) => this.error.set(this.describeError(error, 'Could not add the holiday.')),
      });
  }

  protected removeHoliday(id: string): void {
    if (!this.canManage() || this.isSaving()) return;
    this.startSave();
    this.api.removeLeaveHoliday(id).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: () => {
        this.calendar.update((calendar) => ({
          ...calendar,
          holidays: calendar.holidays.filter((holiday) => holiday.id !== id),
        }));
        this.success.set('Holiday removed.');
      },
      error: (error) => this.error.set(this.describeError(error, 'Could not remove the holiday.')),
    });
  }

  protected submitRequest(form: NgForm): void {
    if (form.invalid || !this.canSubmit() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.startSave();
    this.api.submitEmployeeLeave({
      employeeId: this.canManage() ? this.requestDraft.employeeId || null : null,
      leaveTypeId: this.requestDraft.leaveTypeId,
      startDate: this.requestDraft.startDate,
      endDate: this.requestDraft.endDate,
      reason: this.requestDraft.reason.trim(),
      isHalfDay: this.requestDraft.dayPortion === 'half',
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (request) => {
        this.requests.update((requests) => [request, ...requests]);
        this.requestDraft = {
          employeeId: this.canManage() ? this.requestDraft.employeeId : '',
          leaveTypeId: '',
          startDate: this.todayLocal(),
          endDate: this.todayLocal(),
          reason: '',
          dayPortion: 'full',
        };
        form.resetForm(this.requestDraft);
        this.success.set(request.notificationWarning
          ? `Leave request submitted for approval. ${request.notificationWarning}`
          : 'Leave request submitted for approval.');
        this.loadBalances(this.selectedEmployeeId() || undefined);
      },
      error: (error) => this.error.set(this.describeError(error, 'Could not submit the leave request.')),
    });
  }

  protected resolveRequest(request: EmployeeLeaveRequest, event: Event, form: NgForm): void {
    const submitter = (event as SubmitEvent).submitter;
    const action = submitter instanceof HTMLButtonElement ? submitter.value : '';
    if (action !== 'approve' && action !== 'reject') return;
    if (!this.canApprove() || this.isSaving()) return;
    const notes = (this.reviewNotes[request.id] ?? '').trim();
    if (action === 'reject' && !notes) {
      const control = form.controls['resolutionNotes'];
      control?.setErrors({ ...control.errors, required: true });
      control?.markAsTouched();
      return;
    }
    this.error.set(null);
    this.success.set(null);
    this.startSave();
    const resolve = action === 'approve'
      ? this.api.approveEmployeeLeave(request.id, notes)
      : this.api.rejectEmployeeLeave(request.id, notes);
    resolve.pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (updated) => {
        this.requests.update((requests) =>
          requests.map((item) => item.id === updated.id ? updated : item),
        );
        this.success.set(updated.notificationWarning
          ? `${action === 'approve' ? 'Leave request approved.' : 'Leave request rejected.'} ${updated.notificationWarning}`
          : action === 'approve' ? 'Leave request approved.' : 'Leave request rejected.');
        this.loadBalances(this.selectedEmployeeId() || undefined);
      },
      error: (error) => this.error.set(this.describeError(error, 'Could not resolve the leave request.')),
    });
  }

  protected withdrawRequest(request: EmployeeLeaveRequest): void {
    if (!this.canWithdraw(request) || this.isSaving() ||
        !window.confirm('Withdraw this pending leave request? This cannot be undone.')) return;
    this.startSave();
    this.api.withdrawEmployeeLeave(request.id)
      .pipe(finalize(() => this.isSaving.set(false)))
      .subscribe({
        next: (updated) => {
          this.requests.update((requests) =>
            requests.map((item) => item.id === updated.id ? updated : item),
          );
          this.success.set('Leave request withdrawn.');
          this.loadBalances(this.selectedEmployeeId() || undefined);
        },
        error: (error) => this.error.set(this.describeError(error, 'Could not withdraw the leave request.')),
      });
  }

  protected canReview(request: EmployeeLeaveRequest): boolean {
    return this.canApprove() &&
      request.status === 'Submitted' &&
      request.submittedById !== this.currentUserId();
  }

  protected canWithdraw(request: EmployeeLeaveRequest): boolean {
    return this.canSubmit() && request.canWithdraw;
  }

  protected isWorkingDay(index: number): boolean {
    return (this.calendar().workingDaysMask & (1 << index)) !== 0;
  }

  private load(): void {
    this.isLoading.set(true);
    this.error.set(null);
    forkJoin({
      types: this.api.leaveTypes(),
      calendar: this.api.leaveCalendar(),
      requests: this.api.employeeLeaveRequests(),
      teamCalendar: this.api.teamLeaveCalendar(
        this.calendarMonth().getFullYear(),
        this.calendarMonth().getMonth() + 1,
      ),
      employees: this.canReadAll() ? this.api.leaveEmployees() : of([] as EmployeeLeaveOption[]),
    }).pipe(finalize(() => this.isLoading.set(false))).subscribe({
      next: (result) => {
        this.leaveTypes.set(result.types);
        this.calendar.set(result.calendar);
        this.requests.set(result.requests);
        this.teamCalendarEntries.set(result.teamCalendar);
        this.employees.set(result.employees);
        const selectedId = this.canReadAll()
          ? (result.employees.some((employee) => employee.id === this.selectedEmployeeId())
            ? this.selectedEmployeeId()
            : result.employees[0]?.id ?? '')
          : '';
        this.selectedEmployeeId.set(selectedId);
        if (selectedId || !this.canReadAll()) this.loadBalances(selectedId || undefined);
        else this.balances.set([]);
      },
      error: (error) => this.error.set(this.describeError(error, 'Could not load employee leave data.')),
    });
  }

  private loadTeamCalendar(): void {
    const month = this.calendarMonth();
    this.error.set(null);
    this.teamCalendarEntries.set([]);
    this.api.teamLeaveCalendar(month.getFullYear(), month.getMonth() + 1).subscribe({
      next: (entries) => this.teamCalendarEntries.set(entries),
      error: (error) => this.error.set(this.describeError(error, 'Could not load the team leave calendar.')),
    });
  }

  private loadBalances(employeeId?: string): void {
    this.isLoadingBalances.set(true);
    this.api.employeeLeaveBalances(employeeId)
      .pipe(finalize(() => this.isLoadingBalances.set(false)))
      .subscribe({
        next: (balances) => this.balances.set(balances),
        error: (error) => this.error.set(this.describeError(error, 'Could not load leave balances.')),
      });
  }

  private startSave(): void {
    this.isSaving.set(true);
    this.error.set(null);
    this.success.set(null);
  }

  private emptyTypeDraft(): Omit<EmployeeLeaveType, 'id'> {
    return {
      code: '',
      name: '',
      isPaid: true,
      tracksBalance: true,
      annualEntitlementDays: 0,
      carryoverCapDays: 0,
      isActive: true,
    };
  }

  private todayLocal(): string {
    const date = new Date();
    return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  }

  private formatLocalDate(date: Date): string {
    return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  }

  private describeError(error: { error?: unknown }, fallback: string): string {
    if (typeof error.error === 'string') return error.error;
    if (error.error && typeof error.error === 'object' && 'title' in error.error) {
      return String((error.error as { title: unknown }).title);
    }
    if (error.error && typeof error.error === 'object' && 'message' in error.error) {
      return String((error.error as { message: unknown }).message);
    }
    return fallback;
  }
}
