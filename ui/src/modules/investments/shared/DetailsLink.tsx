import { Link, type LinkProps } from 'react-router-dom';
import { OPENED_FROM_LIST_STATE } from '../routes';

/** Link to an account/loan details view; lets its back button return to the list it came from. */
export function DetailsLink(props: Omit<LinkProps, 'state'>) {
  return <Link {...props} state={OPENED_FROM_LIST_STATE} />;
}
