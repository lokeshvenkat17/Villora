import { Redirect } from 'expo-router';

import { useDemo } from '../src/state/DemoStateProvider';

/** Entry point: first-time visitors go through the welcome flow, returning ones land on Home. */
export default function Index() {
  const { state, ready } = useDemo();
  if (!ready) return null;
  return <Redirect href={state.onboarded && state.villageId ? '/home' : '/welcome'} />;
}
