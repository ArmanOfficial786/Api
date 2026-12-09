# BillNo API Fix - Testing Guide

## Summary of Changes

The BillNo API (`POST /api/BillNo/list`) has been updated to handle invalid/future Nepali dates gracefully by using a fallback date range. This matches the WebForms behavior where invalid dates still return all active bill numbers.

### Changes Made

1. **BillNoRepository.cs** - Date handling improvements:
   - Now catches invalid date conversions (returns fallback 1970-01-01) and uses a fallback range (last 10 years)
   - Logs warnings when invalid dates are detected
   - Continues query execution instead of throwing an exception

2. **BillNoListRequest DTO** - Request structure enhancement:
   - Added optional `UserId` field to override token claim
   - Added optional `OfficeIds` field for explicit office filtering
   - Maintains backward compatibility with existing clients

## Testing the API

### Scenario 1: Invalid Future Date (2083-08-23)
This reproduces your original issue where the API was returning 404.

**Request:**
```json
POST /api/BillNo/list
Content-Type: application/json

{
  "fromDate": "2083-08-23",
  "toDate": "2083-08-23"
}
```

**Expected Behavior:**
- API returns HTTP 200 (instead of 404 or 500)
- Returns all active bill numbers for the authenticated user
- Warning is logged: "Invalid dates received. FromDate='2083-08-23', ToDate='2083-08-23'. Using fallback range to retrieve all active transactions."
- Uses fallback range: last 10 years from today

### Scenario 2: Valid Nepali Date Format
Test with a valid date that exists in the ComCalendars table.

**Request:**
```json
POST /api/BillNo/list
Content-Type: application/json

{
  "fromDate": "2080/01/01",
  "toDate": "2080/12/30"
}
```

**Expected Behavior:**
- API returns HTTP 200
- Returns bill numbers only within the specified date range
- No fallback logic is triggered

### Scenario 3: Using Optional Fields
Test overriding user/office from token.

**Request:**
```json
POST /api/BillNo/list
Content-Type: application/json

{
  "fromDate": "2083-08-23",
  "toDate": "2083-08-23",
  "userId": 123,
  "officeIds": "1,2,3"
}
```

**Expected Behavior:**
- Bill numbers filtered by the specified UserId and OfficeIds
- Not by the token claims
- Still uses fallback date range since dates are invalid

## Browser DevTools / Postman Testing

1. Add Authentication token to Bearer header
2. Use POST to `{your-api-url}/api/BillNo/list`
3. Send JSON payload with fromDate and toDate (or optional userId/officeIds)
4. Verify response has `isValid: true` and `statusCode: 200`
5. Check Application Logs for warning messages about invalid dates

## Expected Response Format

**Success Response:**
```json
{
  "isValid": true,
  "statusCode": 200,
  "message": null,
  "data": [
	{
	  "id": 1001,
	  "billNo": "John Doe  - M12345 - 1001"
	},
	{
	  "id": 1002,
	  "billNo": "Jane Smith  - M12346 - 1002"
	}
  ]
}
```

**Error Response (Missing Dates):**
```json
{
  "isValid": false,
  "statusCode": 400,
  "message": "From date and To date are required.",
  "data": null
}
```

**Unauthorized Response:**
```json
{
  "isValid": false,
  "statusCode": 401,
  "message": "User id not found in token.",
  "data": null
}
```

## Migration Notes for Frontend

If your frontend was previously checking for 404 errors with invalid dates, you can now:
1. Remove 404 error handling
2. Trust that the API will return 200 with valid data or 400/401 for actual validation errors
3. Optionally pass `userId` and `officeIds` in the request for more control
