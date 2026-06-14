import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';

const API = environment.apiUrl;

// ─── Auth ─────────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private http = inject(HttpClient);

  login(email: string, password: string): Observable<any> {
    return this.http.post(`${API}/auth/login`, { email, password });
  }

  verifyOtp(email: string, otp: string): Observable<any> {
    return this.http.post(`${API}/auth/verify-otp`, { email, otp });
  }

  resendOtp(email: string): Observable<any> {
    return this.http.post(`${API}/auth/resend-otp`, { email });
  }

  changePassword(currentPassword: string, newPassword: string): Observable<any> {
    return this.http.post(`${API}/auth/change-password`, { currentPassword, newPassword });
  }
}

// ─── User ─────────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class UserApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/user`);
  }

  getById(id: number): Observable<any> {
    return this.http.get(`${API}/user/${id}`);
  }

  assignRole(userId: number, role: string): Observable<any> {
    return this.http.post(`${API}/user/assign-role`, { userId, role });
  }

  updateStatus(userId: number, status: string): Observable<any> {
    return this.http.put(`${API}/user/${userId}/status`, { status });
  }
}

// ─── Student ──────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class StudentApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/student`);
  }

  getById(id: number): Observable<any> {
    return this.http.get(`${API}/student/${id}`);
  }

  getByUserId(userId: number): Observable<any> {
    return this.http.get(`${API}/student/user/${userId}`);
  }

  create(dto: any): Observable<any> {
    return this.http.post(`${API}/student`, dto);
  }

  update(id: number, dto: any): Observable<any> {
    return this.http.put(`${API}/student/${id}`, dto);
  }
}

// ─── Enrollment ───────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class EnrollmentApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/enrollment`);
  }

  getByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/enrollment/student/${studentId}`);
  }

  getByCourse(courseId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/enrollment/course/${courseId}`);
  }

  enroll(dto: any): Observable<any> {
    return this.http.post(`${API}/enrollment`, dto);
  }

  drop(enrollId: number): Observable<any> {
    return this.http.put(`${API}/enrollment/${enrollId}/drop`, {});
  }
}

// ─── Course ───────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class CourseApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/Course`);
  }

  getById(id: number): Observable<any> {
    return this.http.get(`${API}/Course/${id}`);
  }

  create(dto: any): Observable<any> {
    return this.http.post(`${API}/Course`, dto);
  }

  update(id: number, dto: any): Observable<any> {
    return this.http.put(`${API}/Course/${id}`, dto);
  }

  delete(id: number): Observable<any> {
    return this.http.delete(`${API}/Course/${id}`);
  }
}

// ─── Department ───────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class DepartmentApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/Department`);
  }

  getById(id: number): Observable<any> {
    return this.http.get(`${API}/Department/${id}`);
  }

  create(dto: any): Observable<any> {
    return this.http.post(`${API}/Department`, dto);
  }

  update(id: number, dto: any): Observable<any> {
    return this.http.put(`${API}/Department/${id}`, dto);
  }
}

// ─── Timetable ────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class TimetableApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/Timetable`);
  }

  getByFaculty(facultyId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/Timetable/faculty/${facultyId}`);
  }

  getByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/Timetable/student/${studentId}`);
  }

  create(dto: any): Observable<any> {
    return this.http.post(`${API}/Timetable`, dto);
  }

  update(id: number, dto: any): Observable<any> {
    return this.http.put(`${API}/Timetable/${id}`, dto);
  }

  delete(id: number): Observable<any> {
    return this.http.delete(`${API}/Timetable/${id}`);
  }

  getRooms(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/Room`);
  }
}

// ─── Attendance ───────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class AttendanceApiService {
  private http = inject(HttpClient);

  getByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/attendance/student/${studentId}`);
  }

  getByCourse(courseId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/attendance/course/${courseId}`);
  }

  getSummaryByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/attendance/summary/student/${studentId}`);
  }

  markBulk(dto: any): Observable<any> {
    return this.http.post(`${API}/attendance/bulk`, dto);
  }
}

// ─── Grading ──────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class GradingApiService {
  private http = inject(HttpClient);

  getByEnrollment(enrollId: number): Observable<any> {
    return this.http.get(`${API}/grades/enrollment/${enrollId}`);
  }

  getByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/grades/student/${studentId}`);
  }

  getByCourse(courseId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/grades/course/${courseId}`);
  }

  submitGrade(dto: any): Observable<any> {
    return this.http.post(`${API}/grades/enrollment/${dto.enrollmentID}`, dto);
  }

  updateGrade(gradeId: number, dto: any): Observable<any> {
    return this.http.put(`${API}/grades/${gradeId}`, dto);
  }

  getTranscript(studentId: number): Observable<any> {
    return this.http.get(`${API}/transcripts/student/${studentId}`);
  }

  generateTranscript(studentId: number): Observable<any> {
    return this.http.post(`${API}/transcripts`, { studentId });
  }
}

// ─── Finance ──────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class FinanceApiService {
  private http = inject(HttpClient);

  getAllInvoices(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/invoice`);
  }

  getInvoicesByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/invoice/student/${studentId}`);
  }

  getUnpaidInvoices(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/invoice/unpaid`);
  }

  getOverdueInvoices(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/invoice/overdue`);
  }

  createInvoice(dto: any): Observable<any> {
    return this.http.post(`${API}/invoice`, dto);
  }

  getAllPayments(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/payment`);
  }

  getPaymentsByInvoice(invoiceId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/payment/invoice/${invoiceId}`);
  }

  getPaymentsByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/payment/student/${studentId}`);
  }

  createPayment(dto: any): Observable<any> {
    return this.http.post(`${API}/payment`, dto);
  }

  getAllScholarships(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/scholarship`);
  }

  getScholarshipsByStudent(studentId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/scholarship/student/${studentId}`);
  }

  createScholarship(dto: any): Observable<any> {
    return this.http.post(`${API}/scholarship`, dto);
  }

  getFinanceSummary(): Observable<any> {
    return this.http.get(`${API}/finance/summary`);
  }
}

// ─── Reporting ────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class ReportingApiService {
  private http = inject(HttpClient);

  getKPIs(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/kpi`);
  }

  getReports(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/report`);
  }

  generateReport(dto: any): Observable<any> {
    return this.http.post(`${API}/report`, dto);
  }

  getAuditPackages(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/auditpackage`);
  }

  generateAuditPackage(dto: any): Observable<any> {
    return this.http.post(`${API}/auditpackage`, dto);
  }
}

// ─── Notification ─────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class NotificationApiService {
  private http = inject(HttpClient);

  getMyNotifications(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/notification/my`);
  }

  markRead(id: number): Observable<any> {
    return this.http.patch(`${API}/notification/${id}/read`, {});
  }

  markAllRead(): Observable<any> {
    return this.http.post(`${API}/notification/read-all`, {});
  }

  getMyTasks(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/task/my`);
  }

  completeTask(id: number): Observable<any> {
    return this.http.patch(`${API}/task/${id}/complete`, {});
  }
}

// ─── Audit Log ────────────────────────────────────────────
@Injectable({ providedIn: 'root' })
export class AuditApiService {
  private http = inject(HttpClient);

  getAll(): Observable<any[]> {
    return this.http.get<any[]>(`${API}/auditlog`);
  }

  getByUser(userId: number): Observable<any[]> {
    return this.http.get<any[]>(`${API}/auditlog/user/${userId}`);
  }
}