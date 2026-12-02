import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Station } from './station.model';
import { StationsService } from './stations.service';

const sample: Station = {
  id: 1,
  mac: 'AA:BB:CC:DD:EE:01',
  ip: '10.0.0.1',
  switchDetails: 'sw-1',
  operatingSystem: 'Windows',
  faculty: 'Policy',
  blockType: 'Manual',
  status: 'Blocked',
  releasedUntil: null,
};

describe('StationsService', () => {
  let service: StationsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(StationsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets all stations without a status parameter', () => {
    let result: Station[] = [];
    service.getStations().subscribe((stations) => (result = stations));

    const req = http.expectOne('/api/stations');
    expect(req.request.method).toBe('GET');
    req.flush([sample]);

    expect(result).toEqual([sample]);
  });

  it('sends ?status=Released when a status is given', () => {
    service.getStations('Released').subscribe();

    const req = http.expectOne((r) => r.url === '/api/stations');
    expect(req.request.params.get('status')).toBe('Released');
    req.flush([]);
  });

  it('sends the search text when there is one', () => {
    service.getStations('Blocked', 'acl').subscribe();

    const req = http.expectOne((r) => r.url === '/api/stations');
    expect(req.request.params.get('status')).toBe('Blocked');
    expect(req.request.params.get('search')).toBe('acl');
    req.flush([]);
  });

  it('trims the search text', () => {
    service.getStations('Blocked', '  acl  ').subscribe();

    const req = http.expectOne((r) => r.url === '/api/stations');
    expect(req.request.params.get('search')).toBe('acl');
    req.flush([]);
  });

  it('leaves the search parameter out when the text is empty or blank', () => {
    service.getStations('Blocked', '').subscribe();
    service.getStations('Blocked', '   ').subscribe();
    service.getStations('Blocked').subscribe();

    const requests = http.match((r) => r.url === '/api/stations');
    expect(requests.length).toBe(3);
    for (const req of requests) {
      expect(req.request.urlWithParams).toBe('/api/stations?status=Blocked');
      req.flush([]);
    }
  });

  it('sends sortBy and sortDir with the other parameters', () => {
    service.getStations('Blocked', 'acl', 'ip', 'desc').subscribe();

    const req = http.expectOne((r) => r.url === '/api/stations');
    expect(req.request.params.get('sortBy')).toBe('ip');
    expect(req.request.params.get('sortDir')).toBe('desc');
    expect(req.request.params.get('search')).toBe('acl');
    req.flush([]);
  });

  it('sends no sort parameters when no sort is given', () => {
    service.getStations('Blocked', 'acl').subscribe();

    const req = http.expectOne((r) => r.url === '/api/stations');
    expect(req.request.params.has('sortBy')).toBe(false);
    expect(req.request.params.has('sortDir')).toBe(false);
    req.flush([]);
  });

  it('releaseStations posts the ids and the hours and returns the result', () => {
    let result: unknown;
    service.releaseStations([1, 2, 3], 10).subscribe((r) => (result = r));

    const req = http.expectOne('/api/stations/release');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ ids: [1, 2, 3], hours: 10 });
    req.flush({ releasedCount: 2, skippedIds: [3] });

    expect(result).toEqual({ releasedCount: 2, skippedIds: [3] });
  });
});
