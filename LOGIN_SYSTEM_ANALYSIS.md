# Login System Analysis

## Plan Requirements (from PlanPOS.md)

### Security Requirements:
1. **Cognito OIDC for web login** (cookie auth) and JWT Bearer for private API
2. **Authorization policies**: Owner, Advisor, Technician via role claims; map Cognito groups → app roles
3. **Cookie flags**: HttpOnly, Secure, SameSite=Lax; **short session idle timeout**
4. **JWT audience/issuer strictly validated**; map Cognito groups to app roles

## Current Implementation Analysis

### ✅ What's Implemented:

1. **Cookie Authentication**
   - Cookie-based authentication is configured
   - Login/Logout pages exist
   - AuthService handles login/logout
   - Employee authentication via email/password

2. **Password Management**
   - BCrypt password hashing
   - PasswordHash stored in Employee table
   - Password can be set when creating/editing employees in Settings
   - Default password "password" auto-set if missing

3. **Employee Management**
   - Employees can be created with passwords
   - Employee roles (Admin, Tech, ServiceAdvisor)
   - Employee permissions system
   - Active/Inactive status

4. **Basic Login Flow**
   - Login page with email/password
   - Registration form for first admin account
   - Redirect to dashboard after login
   - Logout functionality

### ❌ What's Missing or Incorrect:

1. **Cognito OIDC Integration**
   - **PLAN**: "Cognito OIDC for web login"
   - **CURRENT**: Using local cookie authentication with BCrypt
   - **ISSUE**: Cognito code exists but is optional/conditional, not primary method
   - **STATUS**: Not aligned with plan

2. **Cookie Security Flags**
   - **PLAN**: "Cookie flags: HttpOnly, Secure, SameSite=Lax"
   - **CURRENT**: Cookie options don't explicitly set these flags
   - **ISSUE**: Missing explicit cookie security configuration
   - **STATUS**: Needs verification/fix

3. **Session Timeout**
   - **PLAN**: "short session idle timeout"
   - **CURRENT**: `ExpireTimeSpan = TimeSpan.FromDays(30)` (30 days!)
   - **ISSUE**: Way too long, should be much shorter (e.g., 15-30 minutes idle)
   - **STATUS**: Not aligned with plan

4. **Email Verification**
   - **PLAN**: Not explicitly mentioned, but user requested it
   - **CURRENT**: Not implemented
   - **ISSUE**: User wants email verification through email link
   - **STATUS**: Missing feature

5. **Role Mapping from Cognito**
   - **PLAN**: "map Cognito groups → app roles"
   - **CURRENT**: Using local Employee.Role, not mapping from Cognito groups
   - **ISSUE**: If using Cognito, should map groups to roles
   - **STATUS**: Not implemented (but Cognito not primary anyway)

6. **JWT Bearer for Private API**
   - **PLAN**: "JWT Bearer for private API"
   - **CURRENT**: JwtBearer configured but only if Cognito is enabled
   - **ISSUE**: Private API endpoints not implemented yet
   - **STATUS**: Partially configured

### ⚠️ Issues Found:

1. **Login Form Validation**
   - Form validation was running on page load (recently fixed)
   - Button click handler may not be working correctly
   - No proper form validation framework

2. **Password Reset**
   - `/reset-password` page exists but may not be fully functional
   - No "Forgot Password" link on login page
   - No email service for password reset emails

3. **Default Password Behavior**
   - Auto-setting default password "password" is a security risk
   - Should require password change on first login

4. **Cookie Configuration**
   - No explicit HttpOnly, Secure, SameSite settings
   - Cookie expiration is 30 days (too long per plan)

5. **Error Handling**
   - Too much debug logging in production code
   - Error messages could be more user-friendly

## Recommendations

### Critical (Must Fix):
1. **Decide on Auth Strategy**: 
   - If using Cognito: Make it primary, remove local password auth
   - If using local auth: Update plan or make it clear this is a deviation

2. **Fix Cookie Security**:
   - Set HttpOnly = true
   - Set Secure = true (in production)
   - Set SameSite = Lax
   - Reduce session timeout to 15-30 minutes idle

3. **Fix Session Timeout**:
   - Change from 30 days to 15-30 minutes idle timeout
   - Implement sliding expiration properly

### Important (Should Fix):
4. **Email Verification** (if user wants it):
   - Add email service (SMTP/SendGrid/etc.)
   - Add email verification tokens
   - Add verification flow

5. **Password Reset Flow**:
   - Add "Forgot Password" link
   - Implement proper password reset with email
   - Add token expiration for reset links

6. **Remove Debug Code**:
   - Remove excessive Console.WriteLine statements
   - Use proper logging framework

### Nice to Have:
7. **Password Requirements**:
   - Enforce password complexity
   - Require password change on first login
   - Password history to prevent reuse

8. **Account Lockout**:
   - Implement failed login attempt tracking
   - Lock account after X failed attempts

## Current State Summary

**Status**: ✅ **IMPLEMENTED - Dual Authentication System**

The system now supports **both Cognito OIDC (when configured) and local password authentication (as fallback)**:
- ✅ Cognito OIDC is primary when `Cognito:ClientId` is configured
- ✅ Local password auth is fallback when Cognito is not configured
- ✅ Cookie security flags: HttpOnly, Secure (production), SameSite=Lax
- ✅ Session timeout: 15 minutes idle (per plan)
- ✅ Login form validation and button handlers fixed
- ✅ Debug logging removed
- ⚠️ Cognito group to Employee role mapping not yet implemented (needs OIDC events)

**Implementation Details**:
- Login page automatically detects Cognito configuration
- If Cognito configured: Redirects to Cognito OIDC challenge
- If Cognito not configured: Shows local login form
- Cookie authentication always available as fallback
- Session expires after 15 minutes of inactivity

