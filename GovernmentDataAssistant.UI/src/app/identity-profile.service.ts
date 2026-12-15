import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { AccountInfo } from '@azure/msal-browser';
import { firstValueFrom } from 'rxjs';
import { AuthService } from './auth.service';
import { UpdateIdentityProfileRequest } from './models';

@Injectable({ providedIn: 'root' })
export class IdentityProfileService {
  constructor(
    private readonly http: HttpClient,
    private readonly auth: AuthService,
  ) {}

  async updateName(request: UpdateIdentityProfileRequest, account: AccountInfo): Promise<void> {
    const token = await this.auth.getGraphAccessToken(account);
    await firstValueFrom(this.http.patch<void>(
      'https://graph.microsoft.com/v1.0/me',
      request,
      { headers: new HttpHeaders({ Authorization: `Bearer ${token}` }) },
    ));
  }
}
